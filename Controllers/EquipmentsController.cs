using InventoryMvcApp.Data;
using InventoryMvcApp.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace InventoryMvcApp.Controllers;

public class EquipmentsController : Controller
{
    private readonly ApplicationDbContext _context;

    public EquipmentsController(ApplicationDbContext context)
    {
        _context = context;
    }

    // GET: Equipments
    public async Task<IActionResult> Index(string? searchString, int? categoryId)
    {
        var query = _context.Equipments
            .Include(e => e.Category)
            .AsNoTracking()
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(searchString))
        {
            var term = searchString.Trim();
            query = query.Where(e => e.ItemName.Contains(term) || e.AssetTag.Contains(term));
        }

        if (categoryId is > 0)
        {
            query = query.Where(e => e.CategoryId == categoryId);
        }

        var equipments = await query
            .OrderBy(e => e.ItemName)
            .ThenBy(e => e.AssetTag)
            .ToListAsync();

        ViewData["CurrentFilter"] = searchString;
        ViewData["CategoryId"] = categoryId;
        await PopulateCategoriesAsync(categoryId);

        return View(equipments);
    }

    // GET: Equipments/Details/5
    public async Task<IActionResult> Details(int? id)
    {
        if (id is null)
        {
            return NotFound();
        }

        var equipment = await _context.Equipments
            .Include(e => e.Category)
            .AsNoTracking()
            .FirstOrDefaultAsync(e => e.Id == id);

        if (equipment is null)
        {
            return NotFound();
        }

        ViewBag.BorrowRecords = await _context.BorrowRecords
            .Include(br => br.Borrower)
            .Where(br => br.EquipmentId == id)
            .OrderByDescending(br => br.BorrowDate)
            .AsNoTracking()
            .ToListAsync();

        return View(equipment);
    }

    // GET: Equipments/Create
    public async Task<IActionResult> Create()
    {
        await PopulateCategoriesAsync();
        return View(new Equipment { DateAcquired = DateTime.Today, IsOperational = true });
    }

    // POST: Equipments/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        [Bind("AssetTag,ItemName,Brand,CategoryId,UnitCost,TotalQuantity,DateAcquired,IsOperational")] Equipment equipment)
    {
        equipment.AssetTag = equipment.AssetTag?.Trim() ?? "";
        equipment.ItemName = equipment.ItemName?.Trim() ?? "";
        equipment.Brand = equipment.Brand?.Trim() ?? "";

        await ValidateAssetTagAsync(equipment.AssetTag);

        if (ModelState.IsValid)
        {
            // A brand-new item starts with its full quantity available.
            equipment.AvailableStock = equipment.TotalQuantity;
            _context.Add(equipment);
            await _context.SaveChangesAsync();
            TempData["Success"] = $"\"{equipment.ItemName}\" was added to the inventory.";
            return RedirectToAction(nameof(Index));
        }

        await PopulateCategoriesAsync(equipment.CategoryId);
        return View(equipment);
    }

    // GET: Equipments/Edit/5
    public async Task<IActionResult> Edit(int? id)
    {
        if (id is null)
        {
            return NotFound();
        }

        var equipment = await _context.Equipments.FindAsync(id);
        if (equipment is null)
        {
            return NotFound();
        }

        await PopulateCategoriesAsync(equipment.CategoryId);
        return View(equipment);
    }

    // POST: Equipments/Edit/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id,
        [Bind("Id,AssetTag,ItemName,Brand,CategoryId,UnitCost,TotalQuantity,DateAcquired,IsOperational")] Equipment equipment)
    {
        if (id != equipment.Id)
        {
            return NotFound();
        }

        equipment.AssetTag = equipment.AssetTag?.Trim() ?? "";
        equipment.ItemName = equipment.ItemName?.Trim() ?? "";
        equipment.Brand = equipment.Brand?.Trim() ?? "";

        await ValidateAssetTagAsync(equipment.AssetTag, id);

        var existing = await _context.Equipments.FirstOrDefaultAsync(e => e.Id == id);
        if (existing is null)
        {
            return NotFound();
        }

        // Units currently out on loan must remain accounted for.
        var unitsOnLoan = existing.TotalQuantity - existing.AvailableStock;
        if (equipment.TotalQuantity < unitsOnLoan)
        {
            ModelState.AddModelError(nameof(Equipment.TotalQuantity),
                $"{unitsOnLoan} unit(s) are currently borrowed, so the total quantity cannot be lower than that.");
        }

        if (ModelState.IsValid)
        {
            var quantityChange = equipment.TotalQuantity - existing.TotalQuantity;

            existing.AssetTag = equipment.AssetTag;
            existing.ItemName = equipment.ItemName;
            existing.Brand = equipment.Brand;
            existing.CategoryId = equipment.CategoryId;
            existing.UnitCost = equipment.UnitCost;
            existing.TotalQuantity = equipment.TotalQuantity;
            existing.AvailableStock = Math.Clamp(existing.AvailableStock + quantityChange, 0, equipment.TotalQuantity);
            existing.DateAcquired = equipment.DateAcquired;
            existing.IsOperational = equipment.IsOperational;

            await _context.SaveChangesAsync();
            TempData["Success"] = $"\"{existing.ItemName}\" was updated.";
            return RedirectToAction(nameof(Index));
        }

        await PopulateCategoriesAsync(equipment.CategoryId);
        return View(equipment);
    }

    // GET: Equipments/Delete/5
    public async Task<IActionResult> Delete(int? id)
    {
        if (id is null)
        {
            return NotFound();
        }

        var equipment = await _context.Equipments
            .Include(e => e.Category)
            .AsNoTracking()
            .FirstOrDefaultAsync(e => e.Id == id);

        if (equipment is null)
        {
            return NotFound();
        }

        ViewBag.HasBorrowHistory = await _context.BorrowRecords.AnyAsync(br => br.EquipmentId == id);
        return View(equipment);
    }

    // POST: Equipments/Delete/5
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var equipment = await _context.Equipments.FindAsync(id);
        if (equipment is null)
        {
            return NotFound();
        }

        if (await _context.BorrowRecords.AnyAsync(br => br.EquipmentId == id))
        {
            TempData["Error"] = "This equipment has borrowing history and cannot be deleted. Mark it as under repair instead.";
            return RedirectToAction(nameof(Index));
        }

        _context.Equipments.Remove(equipment);
        await _context.SaveChangesAsync();
        TempData["Success"] = $"\"{equipment.ItemName}\" was deleted.";
        return RedirectToAction(nameof(Index));
    }

    private async Task PopulateCategoriesAsync(int? selectedId = null)
    {
        var categories = await _context.Categories
            .OrderBy(c => c.Name)
            .AsNoTracking()
            .ToListAsync();

        ViewBag.Categories = new SelectList(categories, "Id", "Name", selectedId);
    }

    private async Task ValidateAssetTagAsync(string assetTag, int? id = null)
    {
        if (string.IsNullOrWhiteSpace(assetTag))
        {
            return;
        }

        var exists = await _context.Equipments.AnyAsync(e => e.AssetTag == assetTag && e.Id != id);
        if (exists)
        {
            ModelState.AddModelError(nameof(Equipment.AssetTag),
                "That asset tag is already assigned to another equipment.");
        }
    }
}
