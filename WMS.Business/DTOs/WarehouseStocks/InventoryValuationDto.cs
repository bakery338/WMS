using System;

namespace WMS.Business.DTOs.WarehouseStocks
{
    // Represents the inventory valuation data for a product
    // in a specific warehouse.
    public class InventoryValuationDto
    {
        // Product database ID.
        public int ProductId { get; set; }

        // Product identification number.
        public string ProductNumber { get; set; } = string.Empty;

        // Product name.
        public string ProductName { get; set; } = string.Empty;

        // Warehouse database ID.
        public int WarehouseId { get; set; }

        // Warehouse name.
        public string WarehouseName { get; set; } = string.Empty;

        // Total available quantity across active batches.
        public decimal Quantity { get; set; }

        // Product purchase price.
        public decimal PurchasePrice { get; set; }

        // Total inventory value:
        // Quantity multiplied by PurchasePrice.
        public decimal TotalValue { get; set; }
    }
}