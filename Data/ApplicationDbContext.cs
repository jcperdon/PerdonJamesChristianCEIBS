using InventoryMvcApp.Models;
using Microsoft.EntityFrameworkCore;

namespace InventoryMvcApp.Data;

public class ApplicationDbContext : DbContext
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Equipment> Equipments => Set<Equipment>();
    public DbSet<Borrower> Borrowers => Set<Borrower>();
    public DbSet<BorrowRecord> BorrowRecords => Set<BorrowRecord>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Equipment>(entity =>
        {
            entity.HasIndex(e => e.AssetTag).IsUnique();
            entity.Property(e => e.UnitCost).HasPrecision(18, 2);

            entity.HasOne(e => e.Category)
                  .WithMany(c => c.Equipments)
                  .HasForeignKey(e => e.CategoryId)
                  .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<BorrowRecord>(entity =>
        {
            entity.HasOne(br => br.Borrower)
                  .WithMany(b => b.BorrowRecords)
                  .HasForeignKey(br => br.BorrowerId)
                  .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(br => br.Equipment)
                  .WithMany()
                  .HasForeignKey(br => br.EquipmentId)
                  .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
