
using System;
using System.ComponentModel.DataAnnotations;
using WMS.Entities.Products;

namespace WMS.Entities.Batches
{
    public class ProductBatch
    {
        public int Id { get; set; }

        public int ProductId { get; set; }

        public Product? Product { get; set; }

        [StringLength(50)]
        public string BatchNumber { get; set; } = string.Empty;

        public DateTime? ManufactureDate { get; set; }

        public DateTime? ExpiryDate { get; set; }

        [Range(typeof(decimal), "0", "999999999999999.999")]
        public decimal Quantity { get; set; }

        public int WarehouseId { get; set; }

        public Warehouses.Warehouse? Warehouse { get; set; }

        public bool IsActive { get; set; } = true;

        public DateTime CreatedAt { get; set; } = DateTime.Now;
    }
}
