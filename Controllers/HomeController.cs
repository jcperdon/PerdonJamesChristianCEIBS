using System.Diagnostics;
using InventoryMvcApp.Data;
using InventoryMvcApp.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace InventoryMvcApp.Controllers;

public class HomeController : Controller
{
    private readonly ApplicationDbContext _context;

    public HomeController(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index()
    {
        ViewBag.TotalEquipment = await _context.Equipments.CountAsync();
        ViewBag.TotalUnits = await _context.Equipments.SumAsync(e => (int?)e.TotalQuantity) ?? 0;
        ViewBag.AvailableUnits = await _context.Equipments.SumAsync(e => (int?)e.AvailableStock) ?? 0;
        ViewBag.UnderRepair = await _context.Equipments.CountAsync(e => !e.IsOperational);
        ViewBag.ActiveBorrows = await _context.BorrowRecords.CountAsync(br => !br.IsReturned);

        ViewBag.RecentBorrows = await _context.BorrowRecords
            .Include(br => br.Borrower)
            .Include(br => br.Equipment)
            .OrderByDescending(br => br.BorrowDate)
            .Take(5)
            .AsNoTracking()
            .ToListAsync();

        return View();
    }

    public IActionResult Privacy()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
