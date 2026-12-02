using System.ComponentModel.DataAnnotations;

namespace WMS.Entities.Inventory
{
    public class WarehouseStock
    {
        public int Id { get; set; }

        // Product
        public int ProductId { get; set; }
        public Products.Product? Product { get; set; }

        // Warehouse
        public int WarehouseId { get; set; }
        public Warehouses.Warehouse? Warehouse { get; set; }

        // Stock Quantity
        [Range(typeof(decimal), "0", "999999999999999.999")]
        public decimal Quantity { get; set; }

        public DateTime LastUpdatedAt { get; set; } = DateTime.Now;
    }
}