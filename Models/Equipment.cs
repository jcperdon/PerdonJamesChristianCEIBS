using System.ComponentModel.DataAnnotations;
namespace InventoryMvcApp.Models;

public class Equipment
{
    public int Id { get; set; }

    [Required, StringLength(20)]
    [Display(Name = "Asset Tag")]
    public string AssetTag { get; set; } = "";

    [Required, StringLength(100)]
    [Display(Name = "Item Name")]
    public string ItemName { get; set; } = "";

    [Required, StringLength(60)]
    public string Brand { get; set; } = "";

    [Display(Name = "Category")]
    public int CategoryId { get; set; }

    public Category? Category { get; set; }

    [Range(0, 500000)]
    [Display(Name = "Unit Cost (PHP)")]
    public decimal UnitCost { get; set; }

    [Range(1, 500)]
    [Display(Name = "Total Quantity")]
    public int TotalQuantity { get; set; }

    [Range(0, 500)]
    [Display(Name = "Available Stock")]
    public int AvailableStock { get; set; }

    [DataType(DataType.Date)]
    [Display(Name = "Date Acquired")]
    public DateTime DateAcquired { get; set; } = DateTime.Today;

    [Display(Name = "Operational")]
    public bool IsOperational { get; set; } = true;
}
