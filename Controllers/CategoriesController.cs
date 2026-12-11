using InventoryMvcApp.Data;
using InventoryMvcApp.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace InventoryMvcApp.Controllers;

public class CategoriesController : Controller
{
    private readonly ApplicationDbContext _context;

    public CategoriesController(ApplicationDbContext context)
    {
        _context = context;
    }

    // GET: Categories
    public async Task<IActionResult> Index()
    {
        var categories = await _context.Categories
            .Include(c => c.Equipments)
            .OrderBy(c => c.Name)
            .AsNoTracking()
            .ToListAsync();

        return View(categories);
    }

    // GET: Categories/Details/5
    public async Task<IActionResult> Details(int? id)
    {
        if (id is null)
        {
            return NotFound();
        }

        var category = await _context.Categories
            .Include(c => c.Equipments)
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == id);

        if (category is null)
        {
            return NotFound();
        }

        return View(category);
    }

    // GET: Categories/Create
    public IActionResult Create()
    {
        return View(new Category());
    }

    // POST: Categories/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Name")] Category category)
    {
        category.Name = category.Name?.Trim() ?? "";

        if (!string.IsNullOrWhiteSpace(category.Name) &&
            await _context.Categories.AnyAsync(c => c.Name == category.Name))
        {
            ModelState.AddModelError(nameof(Category.Name), "A category with this name already exists.");
        }

        if (ModelState.IsValid)
        {
            _context.Add(category);
            await _context.SaveChangesAsync();
            TempData["Success"] = $"Category \"{category.Name}\" was created.";
            return RedirectToAction(nameof(Index));
        }

        return View(category);
    }

    // GET: Categories/Edit/5
    public async Task<IActionResult> Edit(int? id)
    {
        if (id is null)
        {
            return NotFound();
        }

        var category = await _context.Categories.FindAsync(id);
        if (category is null)
        {
            return NotFound();
        }

        return View(category);
    }

    // POST: Categories/Edit/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("Id,Name")] Category category)
    {
        if (id != category.Id)
        {
            return NotFound();
        }

        category.Name = category.Name?.Trim() ?? "";

        if (!string.IsNullOrWhiteSpace(category.Name) &&
            await _context.Categories.AnyAsync(c => c.Name == category.Name && c.Id != id))
        {
            ModelState.AddModelError(nameof(Category.Name), "A category with this name already exists.");
        }

        if (ModelState.IsValid)
        {
            var existing = await _context.Categories.FindAsync(id);
            if (existing is null)
            {
                return NotFound();
            }

            existing.Name = category.Name;
            await _context.SaveChangesAsync();
            TempData["Success"] = $"Category \"{existing.Name}\" was updated.";
            return RedirectToAction(nameof(Index));
        }

        return View(category);
    }

    // GET: Categories/Delete/5
    public async Task<IActionResult> Delete(int? id)
    {
        if (id is null)
        {
            return NotFound();
        }

        var category = await _context.Categories
            .Include(c => c.Equipments)
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == id);

        if (category is null)
        {
            return NotFound();
        }

        return View(category);
    }

    // POST: Categories/Delete/5
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var category = await _context.Categories.FindAsync(id);
        if (category is null)
        {
            return NotFound();
        }

        if (await _context.Equipments.AnyAsync(e => e.CategoryId == id))
        {
            TempData["Error"] = "This category still has equipment assigned to it and cannot be deleted.";
            return RedirectToAction(nameof(Index));
        }

        _context.Categories.Remove(category);
        await _context.SaveChangesAsync();
        TempData["Success"] = $"Category \"{category.Name}\" was deleted.";
        return RedirectToAction(nameof(Index));
    }
}
