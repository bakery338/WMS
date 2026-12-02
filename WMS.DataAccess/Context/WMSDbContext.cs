

using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

using WMS.Entities.Batches;
using WMS.Entities.Inventory;
using WMS.Entities.Products;
using WMS.Entities.UserWarehouses;
using WMS.Entities.Users;
using WMS.Entities.Warehouses;

namespace WMS.DataAccess.Context
{
    public class WMSDbContext : IdentityDbContext<ApplicationUser>
    {
        public WMSDbContext(DbContextOptions<WMSDbContext> options)
            : base(options)
        {
        }

        // DbSets
        public DbSet<Category> Categories { get; set; }
        public DbSet<Product> Products { get; set; }
        public DbSet<ProductType> ProductTypes { get; set; }
        public DbSet<Warehouse> Warehouses { get; set; }
        public DbSet<WarehouseStock> WarehouseStocks { get; set; }
        public DbSet<ProductImage> ProductImages { get; set; }
        public DbSet<ProductBatch> ProductBatches { get; set; }
        public DbSet<InventoryMovement> InventoryMovements { get; set; }

        // User - Warehouse Relationship
        public DbSet<UserWarehouse> UserWarehouses { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Product - Product Number Sequence
            modelBuilder.HasSequence<int>("ProductNumberSequence")
                .StartsAt(1)
                .IncrementsBy(1);

            // Category - Unique Name
            modelBuilder.Entity<Category>()
                .HasIndex(c => c.Name)
                .IsUnique();

            // ProductType - Unique Name
            modelBuilder.Entity<ProductType>()
                .HasIndex(pt => pt.Name)
                .IsUnique();

            // Warehouse - Unique Index
            modelBuilder.Entity<Warehouse>()
                .HasIndex(w => w.WarehouseCode)
                .IsUnique();

            // Product - Unique ProductNumber
            modelBuilder.Entity<Product>()
                .HasIndex(p => p.ProductNumber)
                .IsUnique();

            // Product - Unique Barcode
            modelBuilder.Entity<Product>()
                .HasIndex(p => p.Barcode)
                .IsUnique()
                .HasFilter("[Barcode] IS NOT NULL AND [Barcode] <> ''");

            // Product - Prices Precision
            modelBuilder.Entity<Product>()
                .Property(p => p.PurchasePrice)
                .HasPrecision(18, 2);

            modelBuilder.Entity<Product>()
                .Property(p => p.SalePrice)
                .HasPrecision(18, 2);

            // Reorder Level Precision
            modelBuilder.Entity<Product>()
                .Property(p => p.ReorderLevel)
                .HasPrecision(18, 3);

            // Product - Category Relationship
            modelBuilder.Entity<Product>()
                .HasOne(p => p.Category)
                .WithMany(c => c.Products)
                .HasForeignKey(p => p.CategoryId)
                .OnDelete(DeleteBehavior.Restrict);

            // Product - ProductType Relationship
            modelBuilder.Entity<Product>()
                .HasOne(p => p.ProductType)
                .WithMany(pt => pt.Products)
                .HasForeignKey(p => p.ProductTypeId)
                .OnDelete(DeleteBehavior.Restrict);

            // ProductImage - Product Relationship
            modelBuilder.Entity<ProductImage>()
                .HasOne(pi => pi.Product)
                .WithMany(p => p.Images)
                .HasForeignKey(pi => pi.ProductId)
                .OnDelete(DeleteBehavior.Cascade);

            // ProductBatch - Product Relationship
            modelBuilder.Entity<ProductBatch>()
                .HasOne(pb => pb.Product)
                .WithMany()
                .HasForeignKey(pb => pb.ProductId)
                .OnDelete(DeleteBehavior.Restrict);

            // ProductBatch - Quantity Precision
            modelBuilder.Entity<ProductBatch>()
                .Property(pb => pb.Quantity)
                .HasPrecision(18, 3);

            // ProductBatch - Warehouse Relationship
            modelBuilder.Entity<ProductBatch>()
                .HasOne(pb => pb.Warehouse)
                .WithMany()
                .HasForeignKey(pb => pb.WarehouseId)
                .OnDelete(DeleteBehavior.Restrict);

            // ProductBatch - Unique Index
            modelBuilder.Entity<ProductBatch>()
                .HasIndex(pb => new
                {
                    pb.ProductId,
                    pb.WarehouseId,
                    pb.BatchNumber
                })
                .IsUnique();

            // InventoryMovement - FromProductBatch Relationship
            modelBuilder.Entity<InventoryMovement>()
                .HasOne(im => im.FromProductBatch)
                .WithMany()
                .HasForeignKey(im => im.FromProductBatchId)
                .OnDelete(DeleteBehavior.Restrict);

            // InventoryMovement - ToProductBatch Relationship
            modelBuilder.Entity<InventoryMovement>()
                .HasOne(im => im.ToProductBatch)
                .WithMany()
                .HasForeignKey(im => im.ToProductBatchId)
                .OnDelete(DeleteBehavior.Restrict);

            // InventoryMovement - Quantity Precision
            modelBuilder.Entity<InventoryMovement>()
                .Property(im => im.Quantity)
                .HasPrecision(18, 3);

            // InventoryMovement - Indexes
            modelBuilder.Entity<InventoryMovement>()
                .HasIndex(im => im.MovementDate);

            modelBuilder.Entity<InventoryMovement>()
                .HasIndex(im => im.MovementType);

            // InventoryMovement - Unique OperationKey
            modelBuilder.Entity<InventoryMovement>()
                .HasIndex(im => im.OperationKey)
                .IsUnique();

            // WarehouseStock - Product Relationship
            modelBuilder.Entity<WarehouseStock>()
                .HasOne(ws => ws.Product)
                .WithMany()
                .HasForeignKey(ws => ws.ProductId)
                .OnDelete(DeleteBehavior.Restrict);

            // WarehouseStock - Warehouse Relationship
            modelBuilder.Entity<WarehouseStock>()
                .HasOne(ws => ws.Warehouse)
                .WithMany()
                .HasForeignKey(ws => ws.WarehouseId)
                .OnDelete(DeleteBehavior.Restrict);

            // WarehouseStock - Unique Index
            modelBuilder.Entity<WarehouseStock>()
                .HasIndex(ws => new
                {
                    ws.ProductId,
                    ws.WarehouseId
                })
                .IsUnique();

            // WarehouseStock - Quantity Precision
            modelBuilder.Entity<WarehouseStock>()
                .Property(ws => ws.Quantity)
                .HasPrecision(18, 3);

            // UserWarehouse - Composite Primary Key
            modelBuilder.Entity<UserWarehouse>()
                .HasKey(uw => new
                {
                    uw.UserId,
                    uw.WarehouseId
                });

            // UserWarehouse - User Relationship
            modelBuilder.Entity<UserWarehouse>()
                .HasOne(uw => uw.User)
                .WithMany()
                .HasForeignKey(uw => uw.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            // UserWarehouse - Warehouse Relationship
            modelBuilder.Entity<UserWarehouse>()
                .HasOne(uw => uw.Warehouse)
                .WithMany()
                .HasForeignKey(uw => uw.WarehouseId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
