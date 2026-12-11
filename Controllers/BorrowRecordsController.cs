using InventoryMvcApp.Data;
using InventoryMvcApp.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace InventoryMvcApp.Controllers;

public class BorrowRecordsController : Controller
{
    private readonly ApplicationDbContext _context;

    public BorrowRecordsController(ApplicationDbContext context)
    {
        _context = context;
    }

    // GET: BorrowRecords
    public async Task<IActionResult> Index(string? searchString, string? status)
    {
        var query = _context.BorrowRecords
            .Include(br => br.Borrower)
            .Include(br => br.Equipment)
            .AsNoTracking()
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(searchString))
        {
            var term = searchString.Trim();
            query = query.Where(br =>
                (br.Borrower != null && (br.Borrower.FullName.Contains(term) || br.Borrower.IdNumber.Contains(term))) ||
                (br.Equipment != null && (br.Equipment.ItemName.Contains(term) || br.Equipment.AssetTag.Contains(term))));
        }

        if (status == "active")
        {
            query = query.Where(br => !br.IsReturned);
        }
        else if (status == "returned")
        {
            query = query.Where(br => br.IsReturned);
        }

        ViewData["CurrentFilter"] = searchString;
        ViewData["CurrentStatus"] = status;

        var records = await query
            .OrderBy(br => br.IsReturned)
            .ThenByDescending(br => br.BorrowDate)
            .ToListAsync();

        return View(records);
    }

    // GET: BorrowRecords/Create
    public async Task<IActionResult> Create(int? equipmentId, int? borrowerId)
    {
        await PopulateListsAsync(borrowerId, equipmentId);

        return View(new BorrowRecord
        {
            BorrowerId = borrowerId ?? 0,
            EquipmentId = equipmentId ?? 0,
            Quantity = 1,
            BorrowDate = DateTime.Now
        });
    }

    // POST: BorrowRecords/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("BorrowerId,EquipmentId,Quantity")] BorrowRecord borrowRecord)
    {
        var borrower = await _context.Borrowers.FindAsync(borrowRecord.BorrowerId);
        var equipment = await _context.Equipments.FindAsync(borrowRecord.EquipmentId);

        if (borrower is null)
        {
            ModelState.AddModelError(nameof(BorrowRecord.BorrowerId), "Please select a valid borrower.");
        }

        if (equipment is null)
        {
            ModelState.AddModelError(nameof(BorrowRecord.EquipmentId), "Please select a valid equipment item.");
        }
        else
        {
            if (!equipment.IsOperational)
            {
                ModelState.AddModelError(nameof(BorrowRecord.EquipmentId),
                    "This equipment is under repair and cannot be borrowed.");
            }

            if (borrowRecord.Quantity < 1)
            {
                ModelState.AddModelError(nameof(BorrowRecord.Quantity), "Quantity must be at least 1.");
            }
            else if (borrowRecord.Quantity > equipment.AvailableStock)
            {
                ModelState.AddModelError(nameof(BorrowRecord.Quantity),
                    $"Only {equipment.AvailableStock} unit(s) of {equipment.ItemName} are available.");
            }
        }

        if (ModelState.IsValid && borrower is not null && equipment is not null)
        {
            equipment.AvailableStock -= borrowRecord.Quantity;

            borrowRecord.BorrowDate = DateTime.Now;
            borrowRecord.IsReturned = false;

            _context.BorrowRecords.Add(borrowRecord);
            await _context.SaveChangesAsync();

            TempData["Success"] =
                $"{borrowRecord.Quantity} unit(s) of \"{equipment.ItemName}\" borrowed by {borrower.FullName}.";

            return RedirectToAction(nameof(Index));
        }

        await PopulateListsAsync(borrowRecord.BorrowerId, borrowRecord.EquipmentId);
        return View(borrowRecord);
    }

    // POST: BorrowRecords/Return/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Return(int id)
    {
        var borrowRecord = await _context.BorrowRecords
            .Include(br => br.Equipment)
            .FirstOrDefaultAsync(br => br.Id == id);

        if (borrowRecord is null)
        {
            return NotFound();
        }

        if (borrowRecord.IsReturned)
        {
            TempData["Error"] = "This borrowing record was already marked as returned.";
            return RedirectToAction(nameof(Index));
        }

        borrowRecord.IsReturned = true;

        if (borrowRecord.Equipment is not null)
        {
            borrowRecord.Equipment.AvailableStock = Math.Min(
                borrowRecord.Equipment.TotalQuantity,
                borrowRecord.Equipment.AvailableStock + borrowRecord.Quantity);
        }

        await _context.SaveChangesAsync();
        TempData["Success"] = "The borrowed equipment was returned and the stock was restored.";
        return RedirectToAction(nameof(Index));
    }

    private async Task PopulateListsAsync(int? borrowerId = null, int? equipmentId = null)
    {
        var borrowers = await _context.Borrowers
            .OrderBy(b => b.FullName)
            .AsNoTracking()
            .ToListAsync();

        var equipments = await _context.Equipments
            .OrderBy(e => e.ItemName)
            .AsNoTracking()
            .ToListAsync();

        ViewBag.Borrowers = new SelectList(borrowers, "Id", "FullName", borrowerId);
        ViewBag.EquipmentList = equipments;
    }
}
