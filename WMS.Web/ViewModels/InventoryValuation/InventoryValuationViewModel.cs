

using Microsoft.AspNetCore.Mvc.Rendering;
using WMS.Business.DTOs.WarehouseStocks;

namespace WMS.Web.ViewModels.InventoryValuation
{
    // This ViewModel carries inventory valuation data
    // from the controller to the report view.
    public class InventoryValuationViewModel
    {
        // Selected product filter.
        // Null means all products.
        public int? ProductId { get; set; }

        // Selected warehouse filter.
        // Null means all warehouses.
        public int? WarehouseId { get; set; }

        // Inventory valuation records displayed in the report.
        public IEnumerable<InventoryValuationDto> Items { get; set; }
            = new List<InventoryValuationDto>();

        // Product dropdown list used by the report filters.
        public IEnumerable<SelectListItem> Products { get; set; }
            = new List<SelectListItem>();

        // Warehouse dropdown list used by the report filters.
        public IEnumerable<SelectListItem> Warehouses { get; set; }
            = new List<SelectListItem>();

        // Calculates the total quantity across all displayed records.
        public decimal TotalQuantity =>
            Items.Sum(item => item.Quantity);

        // Calculates the total inventory value across all displayed records.
        public decimal TotalValue =>
            Items.Sum(item => item.TotalValue);
    }
}