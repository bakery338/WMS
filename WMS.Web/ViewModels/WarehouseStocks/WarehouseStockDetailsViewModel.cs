
using WMS.Entities.Inventory;
using WMS.Entities.Batches;

namespace WMS.Web.ViewModels.WarehouseStocks
{
    public class WarehouseStockDetailsViewModel
    {
        public WarehouseStock Stock { get; set; } = null!;

        public IEnumerable<ProductBatch> Batches { get; set; }
            = Enumerable.Empty<ProductBatch>();

        public IEnumerable<InventoryMovement> Movements { get; set; }
            = Enumerable.Empty<InventoryMovement>();
    }
}
