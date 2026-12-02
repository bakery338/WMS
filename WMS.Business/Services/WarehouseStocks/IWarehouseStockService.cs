
using WMS.Entities.Inventory;
using WMS.Entities.Batches;
using WMS.Business.DTOs.WarehouseStocks;

namespace WMS.Business.Services.WarehouseStocks
{
    // Get all warehouse stocks
    public interface IWarehouseStockService
    {
        Task<IEnumerable<WarehouseStock>> GetAllAsync();

        Task<WarehouseStock?> GetByIdAsync(int id);

        Task<IEnumerable<WarehouseStock>> GetByWarehouseIdAsync(
            int warehouseId);

        Task<IEnumerable<WarehouseStock>> SearchAsync(
            string? searchTerm,
            int? warehouseId);

        // Add opening stock with duplicate submission protection
        Task AddOpeningStockAsync(
            int productId,
            int warehouseId,
            decimal quantity,
            string? batchNumber,
            DateTime? manufactureDate,
            DateTime? expiryDate,
            string? referenceNumber,
            string? notes,
            string operationKey);

        // Get product batches in a specific warehouse
        Task<IEnumerable<ProductBatch>> GetBatchesByProductAndWarehouseAsync(
            int productId,
            int warehouseId);

        // Get inventory movements related to a product in a specific warehouse
        Task<IEnumerable<InventoryMovement>> GetMovementsByProductAndWarehouseAsync(
            int productId,
            int warehouseId);

        // START NEW MODIFICATION: Inventory Movement History

        // Get all inventory movements
        Task<IEnumerable<InventoryMovement>> GetAllMovementsAsync();

        // Search and filter inventory movements.
        // searchTerm: Searches by product name, product number,
        // batch number, and reference number.
        // warehouseId: Filters movements by warehouse.
        // movementType: Filters movements by movement type.
        // fromDate: Includes movements from this date.
        // toDate: Includes movements up to this date.
        Task<IEnumerable<InventoryMovement>> SearchMovementsAsync(
            string? searchTerm,
            int? warehouseId,
            InventoryMovementType? movementType,
            DateTime? fromDate,
            DateTime? toDate);

        // END NEW MODIFICATION: Inventory Movement History

        // Adjust warehouse stock (increase or decrease)
        Task AdjustStockAsync(
            int productId,
            int warehouseId,
            InventoryMovementType adjustmentType,
            decimal quantity,
            string? batchNumber,
            DateTime? manufactureDate,
            DateTime? expiryDate,
            string? referenceNumber,
            string? notes,
            string operationKey);

        // START NEW MODIFICATION: Warehouse Transfer

        // Transfer stock from one warehouse to another.
        // productId: The product to transfer.
        // sourceWarehouseId: The warehouse from which stock will be deducted.
        // destinationWarehouseId: The warehouse receiving the stock.
        // quantity: The quantity to transfer.
        // referenceNumber: Optional transfer reference.
        // notes: Optional notes about the transfer.
        // operationKey: Unique key to prevent duplicate transfer submissions.
        Task TransferStockAsync(
            int productId,
            int sourceWarehouseId,
            int destinationWarehouseId,
            decimal quantity,
            string? referenceNumber,
            string? notes,
            string operationKey);

        // END NEW MODIFICATION: Warehouse Transfer

        // START NEW MODIFICATION: Inventory Valuation Report

        // Gets inventory valuation details.
        // productId: Optional product filter.
        // warehouseId: Optional warehouse filter.
        // Only active batches with positive quantities
        // should contribute to the inventory valuation.
        Task<IEnumerable<InventoryValuationDto>> GetInventoryValuationAsync(
            int? productId,
            int? warehouseId);

        // END NEW MODIFICATION: Inventory Valuation Report
    }
}
