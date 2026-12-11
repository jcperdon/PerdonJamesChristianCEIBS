using InventoryMvcApp.Data;
using InventoryMvcApp.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace InventoryMvcApp.Controllers;

public class BorrowersController : Controller
{
    private readonly ApplicationDbContext _context;

    public BorrowersController(ApplicationDbContext context)
    {
        _context = context;
    }

    // GET: Borrowers
    public async Task<IActionResult> Index(string? searchString)
    {
        var query = _context.Borrowers
            .Include(b => b.BorrowRecords)
            .AsNoTracking()
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(searchString))
        {
            var term = searchString.Trim();
            query = query.Where(b => b.FullName.Contains(term) || b.IdNumber.Contains(term));
        }

        ViewData["CurrentFilter"] = searchString;

        var borrowers = await query
            .OrderBy(b => b.FullName)
            .ToListAsync();

        return View(borrowers);
    }

    // GET: Borrowers/Details/5
    public async Task<IActionResult> Details(int? id)
    {
        if (id is null)
        {
            return NotFound();
        }

        var borrower = await _context.Borrowers
            .Include(b => b.BorrowRecords)
                .ThenInclude(br => br.Equipment)
            .AsNoTracking()
            .FirstOrDefaultAsync(b => b.Id == id);

        if (borrower is null)
        {
            return NotFound();
        }

        return View(borrower);
    }

    // GET: Borrowers/Create
    public IActionResult Create()
    {
        return View(new Borrower());
    }

    // POST: Borrowers/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("FullName,IdNumber")] Borrower borrower)
    {
        borrower.FullName = borrower.FullName?.Trim() ?? "";
        borrower.IdNumber = borrower.IdNumber?.Trim() ?? "";

        if (!string.IsNullOrWhiteSpace(borrower.IdNumber) &&
            await _context.Borrowers.AnyAsync(b => b.IdNumber == borrower.IdNumber))
        {
            ModelState.AddModelError(nameof(Borrower.IdNumber), "A borrower with this ID number already exists.");
        }

        if (ModelState.IsValid)
        {
            _context.Add(borrower);
            await _context.SaveChangesAsync();
            TempData["Success"] = $"Borrower \"{borrower.FullName}\" was registered.";
            return RedirectToAction(nameof(Index));
        }

        return View(borrower);
    }

    // GET: Borrowers/Edit/5
    public async Task<IActionResult> Edit(int? id)
    {
        if (id is null)
        {
            return NotFound();
        }

        var borrower = await _context.Borrowers.FindAsync(id);
        if (borrower is null)
        {
            return NotFound();
        }

        return View(borrower);
    }

    // POST: Borrowers/Edit/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("Id,FullName,IdNumber")] Borrower borrower)
    {
        if (id != borrower.Id)
        {
            return NotFound();
        }

        borrower.FullName = borrower.FullName?.Trim() ?? "";
        borrower.IdNumber = borrower.IdNumber?.Trim() ?? "";

        if (!string.IsNullOrWhiteSpace(borrower.IdNumber) &&
            await _context.Borrowers.AnyAsync(b => b.IdNumber == borrower.IdNumber && b.Id != id))
        {
            ModelState.AddModelError(nameof(Borrower.IdNumber), "A borrower with this ID number already exists.");
        }

        if (ModelState.IsValid)
        {
            var existing = await _context.Borrowers.FindAsync(id);
            if (existing is null)
            {
                return NotFound();
            }

            existing.FullName = borrower.FullName;
            existing.IdNumber = borrower.IdNumber;
            await _context.SaveChangesAsync();
            TempData["Success"] = $"Borrower \"{existing.FullName}\" was updated.";
            return RedirectToAction(nameof(Index));
        }

        return View(borrower);
    }

    // GET: Borrowers/Delete/5
    public async Task<IActionResult> Delete(int? id)
    {
        if (id is null)
        {
            return NotFound();
        }

        var borrower = await _context.Borrowers
            .Include(b => b.BorrowRecords)
            .AsNoTracking()
            .FirstOrDefaultAsync(b => b.Id == id);

        if (borrower is null)
        {
            return NotFound();
        }

        return View(borrower);
    }

    // POST: Borrowers/Delete/5
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var borrower = await _context.Borrowers.FindAsync(id);
        if (borrower is null)
        {
            return NotFound();
        }

        if (await _context.BorrowRecords.AnyAsync(br => br.BorrowerId == id))
        {
            TempData["Error"] = "This borrower has borrowing history and cannot be deleted.";
            return RedirectToAction(nameof(Index));
        }

        _context.Borrowers.Remove(borrower);
        await _context.SaveChangesAsync();
        TempData["Success"] = $"Borrower \"{borrower.FullName}\" was deleted.";
        return RedirectToAction(nameof(Index));
    }
}
