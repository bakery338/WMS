
using System.Data;
using System.Data.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using WMS.DataAccess.Context;
using WMS.Entities.Inventory;
using WMS.Entities.Batches;
using WMS.Business.DTOs.WarehouseStocks;

namespace WMS.Business.Services.WarehouseStocks
{
    public class WarehouseStockService : IWarehouseStockService
    {
        private readonly WMSDbContext _context;

        public WarehouseStockService(WMSDbContext context)
        {
            _context = context;
        }

        // START NEW MODIFICATION: Inventory Application Lock

        // Acquires an exclusive SQL Server application lock for a product
        // in a specific warehouse. The lock is released when the transaction ends.
        private async Task AcquireStockLockAsync(
            int productId,
            int warehouseId,
            IDbContextTransaction transaction)
        {
            var connection = _context.Database.GetDbConnection();

            await using var command = connection.CreateCommand();

            command.Transaction = transaction.GetDbTransaction();

            var resourceName = $"WMS:Stock:{productId}:{warehouseId}";

            command.CommandText = @"
                DECLARE @result int;

                EXEC @result = sys.sp_getapplock
                    @Resource = @resource,
                    @LockMode = 'Exclusive',
                    @LockOwner = 'Transaction',
                    @LockTimeout = 15000;

                SELECT @result;
            ";

            var parameter = command.CreateParameter();
            parameter.ParameterName = "@resource";
            parameter.Value = resourceName;

            command.Parameters.Add(parameter);

            var result = await command.ExecuteScalarAsync();

            if (result == null ||
                result == DBNull.Value ||
                Convert.ToInt32(result) < 0)
            {
                throw new InvalidOperationException(
                    "Unable to acquire the inventory lock. Please try again.");
            }
        }

        // END NEW MODIFICATION: Inventory Application Lock

        // START NEW MODIFICATION: Shared Quantity Validation

        // Validates that quantity is positive and has no more than
        // three decimal places to match database precision (18,3).
        private static void ValidateQuantity(
            decimal quantity,
            string errorMessage)
        {
            if (quantity <= 0 ||
                decimal.Round(quantity, 3) != quantity)
            {
                throw new InvalidOperationException(errorMessage);
            }
        }

        // END NEW MODIFICATION: Shared Quantity Validation

        // Get all warehouse stocks
        public async Task<IEnumerable<WarehouseStock>> GetAllAsync()
        {
            return await _context.WarehouseStocks
                .Include(ws => ws.Product)
                .Include(ws => ws.Warehouse)
                .OrderBy(ws => ws.Product!.Name)
                .ToListAsync();
        }

        // Get stock by ID
        public async Task<WarehouseStock?> GetByIdAsync(int id)
        {
            return await _context.WarehouseStocks
                .Include(ws => ws.Product)
                .Include(ws => ws.Warehouse)
                .FirstOrDefaultAsync(ws => ws.Id == id);
        }

        // Get stocks by warehouse
        public async Task<IEnumerable<WarehouseStock>> GetByWarehouseIdAsync(
            int warehouseId)
        {
            return await _context.WarehouseStocks
                .Include(ws => ws.Product)
                .Include(ws => ws.Warehouse)
                .Where(ws => ws.WarehouseId == warehouseId)
                .OrderBy(ws => ws.Product!.Name)
                .ToListAsync();
        }

        // Search warehouse stocks
        public async Task<IEnumerable<WarehouseStock>> SearchAsync(
            string? searchTerm,
            int? warehouseId)
        {
            var query = _context.WarehouseStocks
                .Include(ws => ws.Product)
                .Include(ws => ws.Warehouse)
                .AsQueryable();

            if (warehouseId.HasValue && warehouseId.Value > 0)
            {
                query = query.Where(
                    ws => ws.WarehouseId == warehouseId.Value);
            }

            if (!string.IsNullOrWhiteSpace(searchTerm))
            {
                searchTerm = searchTerm.Trim();

                query = query.Where(ws =>
                    ws.Product!.Name.Contains(searchTerm) ||
                    ws.Product.ProductNumber.Contains(searchTerm) ||
                    (ws.Product.Barcode != null &&
                     ws.Product.Barcode.Contains(searchTerm)));
            }

            return await query
                .OrderBy(ws => ws.Product!.Name)
                .ToListAsync();
        }

        // START OPENING STOCK MODIFICATION

        // Add opening stock with duplicate submission protection
        public async Task AddOpeningStockAsync(
            int productId,
            int warehouseId,
            decimal quantity,
            string? batchNumber,
            DateTime? manufactureDate,
            DateTime? expiryDate,
            string? referenceNumber,
            string? notes,
            string operationKey)
        {
            if (string.IsNullOrWhiteSpace(operationKey) ||
                !Guid.TryParse(operationKey, out _))
            {
                throw new InvalidOperationException(
                    "Invalid operation key.");
            }

            operationKey = operationKey.Trim();

            ValidateQuantity(
                quantity,
                "Quantity must be greater than zero and have no more than three decimal places.");

            if (manufactureDate.HasValue &&
                expiryDate.HasValue &&
                expiryDate.Value < manufactureDate.Value)
            {
                throw new InvalidOperationException(
                    "Expiry date cannot be earlier than manufacture date.");
            }

            if (string.IsNullOrWhiteSpace(batchNumber))
            {
                batchNumber = $"BTH-{Guid.NewGuid():N}";
            }
            else
            {
                batchNumber = batchNumber.Trim();
            }

            await using var transaction =
                await _context.Database.BeginTransactionAsync(
                    IsolationLevel.Serializable);

            try
            {
                await AcquireStockLockAsync(
                    productId,
                    warehouseId,
                    transaction);

                var productExists = await _context.Products
                    .AnyAsync(p => p.Id == productId && p.IsActive);

                if (!productExists)
                {
                    throw new InvalidOperationException(
                        "Selected product does not exist or is inactive.");
                }

                var warehouseExists = await _context.Warehouses
                    .AnyAsync(w => w.Id == warehouseId && w.IsActive);

                if (!warehouseExists)
                {
                    throw new InvalidOperationException(
                        "Selected warehouse does not exist or is inactive.");
                }

                var operationExists = await _context.InventoryMovements
                    .AnyAsync(im => im.OperationKey == operationKey);

                if (operationExists)
                {
                    throw new InvalidOperationException(
                        "This operation has already been processed.");
                }

                var batchExists = await _context.ProductBatches
                    .AnyAsync(pb =>
                        pb.ProductId == productId &&
                        pb.WarehouseId == warehouseId &&
                        pb.BatchNumber == batchNumber);

                if (batchExists)
                {
                    throw new InvalidOperationException(
                        "This batch number already exists for this product in this warehouse.");
                }

                var productBatch = new ProductBatch
                {
                    ProductId = productId,
                    WarehouseId = warehouseId,
                    BatchNumber = batchNumber,
                    Quantity = quantity,
                    ManufactureDate = manufactureDate,
                    ExpiryDate = expiryDate,
                    IsActive = true,
                    CreatedAt = DateTime.Now
                };

                _context.ProductBatches.Add(productBatch);

                await _context.SaveChangesAsync();

                var movement = new InventoryMovement
                {
                    MovementType = InventoryMovementType.OpeningBalance,
                    ToProductBatchId = productBatch.Id,
                    Quantity = quantity,
                    MovementDate = DateTime.Now,
                    ReferenceNumber = referenceNumber,
                    Notes = notes,
                    CreatedAt = DateTime.Now,
                    OperationKey = operationKey
                };

                _context.InventoryMovements.Add(movement);

                var warehouseStock = await _context.WarehouseStocks
                    .FirstOrDefaultAsync(ws =>
                        ws.ProductId == productId &&
                        ws.WarehouseId == warehouseId);

                if (warehouseStock == null)
                {
                    warehouseStock = new WarehouseStock
                    {
                        ProductId = productId,
                        WarehouseId = warehouseId,
                        Quantity = quantity,
                        LastUpdatedAt = DateTime.Now
                    };

                    _context.WarehouseStocks.Add(warehouseStock);
                }
                else
                {
                    warehouseStock.Quantity += quantity;
                    warehouseStock.LastUpdatedAt = DateTime.Now;
                }

                await _context.SaveChangesAsync();

                await transaction.CommitAsync();
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        // END OPENING STOCK MODIFICATION

        // Get all batches for a product in a specific warehouse
        public async Task<IEnumerable<ProductBatch>>
            GetBatchesByProductAndWarehouseAsync(
                int productId,
                int warehouseId)
        {
            return await _context.ProductBatches
                .Include(pb => pb.Product)
                .Include(pb => pb.Warehouse)
                .Where(pb =>
                    pb.ProductId == productId &&
                    pb.WarehouseId == warehouseId)
                .OrderBy(pb => pb.ExpiryDate)
                .ThenByDescending(pb => pb.CreatedAt)
                .ToListAsync();
        }

        // Get all movements related to a product in a specific warehouse
        public async Task<IEnumerable<InventoryMovement>>
            GetMovementsByProductAndWarehouseAsync(
                int productId,
                int warehouseId)
        {
            return await _context.InventoryMovements
                .Include(im => im.FromProductBatch)
                    .ThenInclude(pb => pb!.Product)
                .Include(im => im.FromProductBatch)
                    .ThenInclude(pb => pb!.Warehouse)
                .Include(im => im.ToProductBatch)
                    .ThenInclude(pb => pb!.Product)
                .Include(im => im.ToProductBatch)
                    .ThenInclude(pb => pb!.Warehouse)
                .Where(im =>
                    (im.FromProductBatch != null &&
                     im.FromProductBatch.ProductId == productId &&
                     im.FromProductBatch.WarehouseId == warehouseId)
                    ||
                    (im.ToProductBatch != null &&
                     im.ToProductBatch.ProductId == productId &&
                     im.ToProductBatch.WarehouseId == warehouseId))
                .OrderByDescending(im => im.MovementDate)
                .ToListAsync();
        }

        // Get all inventory movements
        public async Task<IEnumerable<InventoryMovement>> GetAllMovementsAsync()
        {
            return await _context.InventoryMovements
                .Include(im => im.FromProductBatch)
                    .ThenInclude(pb => pb!.Product)
                .Include(im => im.FromProductBatch)
                    .ThenInclude(pb => pb!.Warehouse)
                .Include(im => im.ToProductBatch)
                    .ThenInclude(pb => pb!.Product)
                .Include(im => im.ToProductBatch)
                    .ThenInclude(pb => pb!.Warehouse)
                .OrderByDescending(im => im.MovementDate)
                .ToListAsync();
        }

        // Search and filter inventory movements
        public async Task<IEnumerable<InventoryMovement>> SearchMovementsAsync(
            string? searchTerm,
            int? warehouseId,
            InventoryMovementType? movementType,
            DateTime? fromDate,
            DateTime? toDate)
        {
            var query = _context.InventoryMovements
                .Include(im => im.FromProductBatch)
                    .ThenInclude(pb => pb!.Product)
                .Include(im => im.FromProductBatch)
                    .ThenInclude(pb => pb!.Warehouse)
                .Include(im => im.ToProductBatch)
                    .ThenInclude(pb => pb!.Product)
                .Include(im => im.ToProductBatch)
                    .ThenInclude(pb => pb!.Warehouse)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(searchTerm))
            {
                searchTerm = searchTerm.Trim();

                query = query.Where(im =>
                    (im.FromProductBatch != null &&
                     im.FromProductBatch.Product != null &&
                     (im.FromProductBatch.Product.Name.Contains(searchTerm) ||
                      im.FromProductBatch.Product.ProductNumber.Contains(searchTerm) ||
                      im.FromProductBatch.BatchNumber.Contains(searchTerm)))
                    ||
                    (im.ToProductBatch != null &&
                     im.ToProductBatch.Product != null &&
                     (im.ToProductBatch.Product.Name.Contains(searchTerm) ||
                      im.ToProductBatch.Product.ProductNumber.Contains(searchTerm) ||
                      im.ToProductBatch.BatchNumber.Contains(searchTerm)))
                    ||
                    (im.ReferenceNumber != null &&
                     im.ReferenceNumber.Contains(searchTerm)));
            }

            if (warehouseId.HasValue && warehouseId.Value > 0)
            {
                query = query.Where(im =>
                    (im.FromProductBatch != null &&
                     im.FromProductBatch.WarehouseId == warehouseId.Value)
                    ||
                    (im.ToProductBatch != null &&
                     im.ToProductBatch.WarehouseId == warehouseId.Value));
            }

            if (movementType.HasValue)
            {
                query = query.Where(im =>
                    im.MovementType == movementType.Value);
            }

            if (fromDate.HasValue)
            {
                var startDate = fromDate.Value.Date;

                query = query.Where(im =>
                    im.MovementDate >= startDate);
            }

            if (toDate.HasValue)
            {
                var endDateExclusive = toDate.Value.Date.AddDays(1);

                query = query.Where(im =>
                    im.MovementDate < endDateExclusive);
            }

            return await query
                .OrderByDescending(im => im.MovementDate)
                .ToListAsync();
        }

        // START STOCK ADJUSTMENT MODIFICATION

        // Adjust warehouse stock (increase or decrease)
        public async Task AdjustStockAsync(
            int productId,
            int warehouseId,
            InventoryMovementType adjustmentType,
            decimal quantity,
            string? batchNumber,
            DateTime? manufactureDate,
            DateTime? expiryDate,
            string? referenceNumber,
            string? notes,
            string operationKey)
        {
            if (string.IsNullOrWhiteSpace(operationKey) ||
                !Guid.TryParse(operationKey, out _))
            {
                throw new InvalidOperationException(
                    "Invalid operation key.");
            }

            operationKey = operationKey.Trim();

            if (adjustmentType != InventoryMovementType.AdjustmentIn &&
                adjustmentType != InventoryMovementType.AdjustmentOut)
            {
                throw new InvalidOperationException(
                    "Invalid stock adjustment type.");
            }

            ValidateQuantity(
                quantity,
                "Adjustment quantity must be greater than zero and have no more than three decimal places.");

            if (manufactureDate.HasValue &&
                expiryDate.HasValue &&
                expiryDate.Value < manufactureDate.Value)
            {
                throw new InvalidOperationException(
                    "Expiry date cannot be earlier than manufacture date.");
            }

            await using var transaction =
                await _context.Database.BeginTransactionAsync(
                    IsolationLevel.Serializable);

            try
            {
                await AcquireStockLockAsync(
                    productId,
                    warehouseId,
                    transaction);

                var productExists = await _context.Products
                    .AnyAsync(p => p.Id == productId && p.IsActive);

                if (!productExists)
                {
                    throw new InvalidOperationException(
                        "Selected product does not exist or is inactive.");
                }

                var warehouseExists = await _context.Warehouses
                    .AnyAsync(w => w.Id == warehouseId && w.IsActive);

                if (!warehouseExists)
                {
                    throw new InvalidOperationException(
                        "Selected warehouse does not exist or is inactive.");
                }

                var operationExists = await _context.InventoryMovements
                    .AnyAsync(im => im.OperationKey == operationKey);

                if (operationExists)
                {
                    throw new InvalidOperationException(
                        "This operation has already been processed.");
                }

                var warehouseStock = await _context.WarehouseStocks
                    .FirstOrDefaultAsync(ws =>
                        ws.ProductId == productId &&
                        ws.WarehouseId == warehouseId);

                if (adjustmentType == InventoryMovementType.AdjustmentOut)
                {
                    if (warehouseStock == null ||
                        warehouseStock.Quantity < quantity)
                    {
                        throw new InvalidOperationException(
                            "Insufficient warehouse stock for this adjustment.");
                    }
                }

                var now = DateTime.Now;

                if (adjustmentType == InventoryMovementType.AdjustmentIn)
                {
                    if (string.IsNullOrWhiteSpace(batchNumber))
                    {
                        batchNumber = $"ADJ-{Guid.NewGuid():N}";
                    }
                    else
                    {
                        batchNumber = batchNumber.Trim();
                    }

                    var batchExists = await _context.ProductBatches
                        .AnyAsync(pb =>
                            pb.ProductId == productId &&
                            pb.WarehouseId == warehouseId &&
                            pb.BatchNumber == batchNumber);

                    if (batchExists)
                    {
                        throw new InvalidOperationException(
                            "This batch number already exists for this product in this warehouse.");
                    }

                    var newBatch = new ProductBatch
                    {
                        ProductId = productId,
                        WarehouseId = warehouseId,
                        BatchNumber = batchNumber,
                        Quantity = quantity,
                        ManufactureDate = manufactureDate,
                        ExpiryDate = expiryDate,
                        IsActive = true,
                        CreatedAt = now
                    };

                    _context.ProductBatches.Add(newBatch);

                    await _context.SaveChangesAsync();

                    var movement = new InventoryMovement
                    {
                        MovementType = InventoryMovementType.AdjustmentIn,
                        ToProductBatchId = newBatch.Id,
                        Quantity = quantity,
                        MovementDate = now,
                        ReferenceNumber = referenceNumber,
                        Notes = notes,
                        CreatedAt = now,
                        OperationKey = operationKey
                    };

                    _context.InventoryMovements.Add(movement);
                }
                else
                {
                    var batches = await _context.ProductBatches
                        .Where(pb =>
                            pb.ProductId == productId &&
                            pb.WarehouseId == warehouseId &&
                            pb.IsActive &&
                            pb.Quantity > 0)
                        .OrderBy(pb => pb.ExpiryDate == null)
                        .ThenBy(pb => pb.ExpiryDate)
                        .ThenBy(pb => pb.CreatedAt)
                        .ToListAsync();

                    var totalBatchQuantity = batches.Sum(pb => pb.Quantity);

                    if (totalBatchQuantity < quantity)
                    {
                        throw new InvalidOperationException(
                            "The available batch quantities are insufficient for this adjustment.");
                    }

                    var remainingQuantity = quantity;
                    var isFirstMovement = true;

                    foreach (var batch in batches)
                    {
                        if (remainingQuantity <= 0)
                        {
                            break;
                        }

                        var deductedQuantity = Math.Min(
                            batch.Quantity,
                            remainingQuantity);

                        batch.Quantity -= deductedQuantity;

                        if (batch.Quantity == 0)
                        {
                            batch.IsActive = false;
                        }

                        var movement = new InventoryMovement
                        {
                            MovementType = InventoryMovementType.AdjustmentOut,
                            FromProductBatchId = batch.Id,
                            Quantity = deductedQuantity,
                            MovementDate = now,
                            ReferenceNumber = referenceNumber,
                            Notes = notes,
                            CreatedAt = now,
                            OperationKey = isFirstMovement
                                ? operationKey
                                : Guid.NewGuid().ToString()
                        };

                        _context.InventoryMovements.Add(movement);

                        isFirstMovement = false;
                        remainingQuantity -= deductedQuantity;
                    }

                    if (remainingQuantity > 0)
                    {
                        throw new InvalidOperationException(
                            "Unable to complete the stock adjustment.");
                    }
                }

                if (warehouseStock == null)
                {
                    warehouseStock = new WarehouseStock
                    {
                        ProductId = productId,
                        WarehouseId = warehouseId,
                        Quantity = quantity,
                        LastUpdatedAt = now
                    };

                    _context.WarehouseStocks.Add(warehouseStock);
                }
                else
                {
                    if (adjustmentType == InventoryMovementType.AdjustmentIn)
                    {
                        warehouseStock.Quantity += quantity;
                    }
                    else
                    {
                        warehouseStock.Quantity -= quantity;
                    }

                    warehouseStock.LastUpdatedAt = now;
                }

                await _context.SaveChangesAsync();

                await transaction.CommitAsync();
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        // END STOCK ADJUSTMENT MODIFICATION

        // START NEW MODIFICATION: Warehouse Transfer

        // Transfer stock from a source warehouse to a destination warehouse.
        // The transfer uses FEFO and preserves original batch information.
        public async Task TransferStockAsync(
            int productId,
            int sourceWarehouseId,
            int destinationWarehouseId,
            decimal quantity,
            string? referenceNumber,
            string? notes,
            string operationKey)
        {
            if (string.IsNullOrWhiteSpace(operationKey) ||
                !Guid.TryParse(operationKey, out _))
            {
                throw new InvalidOperationException(
                    "Invalid operation key.");
            }

            operationKey = operationKey.Trim();

            if (sourceWarehouseId == destinationWarehouseId)
            {
                throw new InvalidOperationException(
                    "Source and destination warehouses must be different.");
            }

            ValidateQuantity(
                quantity,
                "Transfer quantity must be greater than zero and have no more than three decimal places.");

            await using var transaction =
                await _context.Database.BeginTransactionAsync(
                    IsolationLevel.Serializable);

            try
            {
                var warehouseIds = new[]
                {
                    sourceWarehouseId,
                    destinationWarehouseId
                }
                .OrderBy(id => id)
                .ToArray();

                foreach (var lockedWarehouseId in warehouseIds)
                {
                    await AcquireStockLockAsync(
                        productId,
                        lockedWarehouseId,
                        transaction);
                }

                var productExists = await _context.Products
                    .AnyAsync(p => p.Id == productId && p.IsActive);

                if (!productExists)
                {
                    throw new InvalidOperationException(
                        "Selected product does not exist or is inactive.");
                }

                var sourceWarehouseExists = await _context.Warehouses
                    .AnyAsync(w =>
                        w.Id == sourceWarehouseId &&
                        w.IsActive);

                if (!sourceWarehouseExists)
                {
                    throw new InvalidOperationException(
                        "Source warehouse does not exist or is inactive.");
                }

                var destinationWarehouseExists = await _context.Warehouses
                    .AnyAsync(w =>
                        w.Id == destinationWarehouseId &&
                        w.IsActive);

                if (!destinationWarehouseExists)
                {
                    throw new InvalidOperationException(
                        "Destination warehouse does not exist or is inactive.");
                }

                var operationExists = await _context.InventoryMovements
                    .AnyAsync(im => im.OperationKey == operationKey);

                if (operationExists)
                {
                    throw new InvalidOperationException(
                        "This transfer has already been processed.");
                }

                var sourceStock = await _context.WarehouseStocks
                    .FirstOrDefaultAsync(ws =>
                        ws.ProductId == productId &&
                        ws.WarehouseId == sourceWarehouseId);

                if (sourceStock == null ||
                    sourceStock.Quantity < quantity)
                {
                    throw new InvalidOperationException(
                        "Insufficient warehouse stock for this transfer.");
                }

                var sourceBatches = await _context.ProductBatches
                    .Where(pb =>
                        pb.ProductId == productId &&
                        pb.WarehouseId == sourceWarehouseId &&
                        pb.IsActive &&
                        pb.Quantity > 0)
                    .OrderBy(pb => pb.ExpiryDate == null)
                    .ThenBy(pb => pb.ExpiryDate)
                    .ThenBy(pb => pb.CreatedAt)
                    .ToListAsync();

                var availableBatchQuantity =
                    sourceBatches.Sum(pb => pb.Quantity);

                if (availableBatchQuantity < quantity)
                {
                    throw new InvalidOperationException(
                        "The available batch quantities are insufficient for this transfer.");
                }

                var destinationStock = await _context.WarehouseStocks
                    .FirstOrDefaultAsync(ws =>
                        ws.ProductId == productId &&
                        ws.WarehouseId == destinationWarehouseId);

                var now = DateTime.Now;
                var remainingQuantity = quantity;
                var isFirstMovement = true;

                foreach (var sourceBatch in sourceBatches)
                {
                    if (remainingQuantity <= 0)
                    {
                        break;
                    }

                    var transferredQuantity = Math.Min(
                        sourceBatch.Quantity,
                        remainingQuantity);

                    var destinationBatch = await _context.ProductBatches
                        .FirstOrDefaultAsync(pb =>
                            pb.ProductId == productId &&
                            pb.WarehouseId == destinationWarehouseId &&
                            pb.BatchNumber == sourceBatch.BatchNumber);

                    if (destinationBatch != null)
                    {
                        if (destinationBatch.ManufactureDate !=
                                sourceBatch.ManufactureDate ||
                            destinationBatch.ExpiryDate !=
                                sourceBatch.ExpiryDate)
                        {
                            throw new InvalidOperationException(
                                "The matching destination batch has different manufacture or expiry dates.");
                        }

                        destinationBatch.Quantity += transferredQuantity;
                        destinationBatch.IsActive = true;
                    }
                    else
                    {
                        destinationBatch = new ProductBatch
                        {
                            ProductId = sourceBatch.ProductId,
                            WarehouseId = destinationWarehouseId,
                            BatchNumber = sourceBatch.BatchNumber,
                            ManufactureDate = sourceBatch.ManufactureDate,
                            ExpiryDate = sourceBatch.ExpiryDate,
                            Quantity = transferredQuantity,
                            IsActive = true,
                            CreatedAt = now
                        };

                        _context.ProductBatches.Add(destinationBatch);

                        await _context.SaveChangesAsync();
                    }

                    sourceBatch.Quantity -= transferredQuantity;

                    if (sourceBatch.Quantity == 0)
                    {
                        sourceBatch.IsActive = false;
                    }

                    var movement = new InventoryMovement
                    {
                        MovementType = InventoryMovementType.Transfer,
                        FromProductBatchId = sourceBatch.Id,
                        ToProductBatchId = destinationBatch.Id,
                        Quantity = transferredQuantity,
                        MovementDate = now,
                        ReferenceNumber = referenceNumber,
                        Notes = notes,
                        CreatedAt = now,
                        OperationKey = isFirstMovement
                            ? operationKey
                            : Guid.NewGuid().ToString()
                    };

                    _context.InventoryMovements.Add(movement);

                    isFirstMovement = false;
                    remainingQuantity -= transferredQuantity;
                }

                if (remainingQuantity > 0)
                {
                    throw new InvalidOperationException(
                        "Unable to complete the warehouse transfer.");
                }

                sourceStock.Quantity -= quantity;
                sourceStock.LastUpdatedAt = now;

                if (destinationStock == null)
                {
                    destinationStock = new WarehouseStock
                    {
                        ProductId = productId,
                        WarehouseId = destinationWarehouseId,
                        Quantity = quantity,
                        LastUpdatedAt = now
                    };

                    _context.WarehouseStocks.Add(destinationStock);
                }
                else
                {
                    destinationStock.Quantity += quantity;
                    destinationStock.LastUpdatedAt = now;
                }

                await _context.SaveChangesAsync();

                await transaction.CommitAsync();
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        // END NEW MODIFICATION: Warehouse Transfer

        // START NEW MODIFICATION: Inventory Valuation Report

        // Gets inventory valuation grouped by product and warehouse.
        // Only active batches with positive quantities are included.
        // Optional product and warehouse filters can be applied.
        public async Task<IEnumerable<InventoryValuationDto>>
            GetInventoryValuationAsync(
                int? productId,
                int? warehouseId)
        {
            // Start with active batches that have a positive quantity.
            var query = _context.ProductBatches
                .AsNoTracking()
                .Where(pb =>
                    pb.IsActive &&
                    pb.Quantity > 0);

            // Apply the product filter when a product is selected.
            if (productId.HasValue && productId.Value > 0)
            {
                query = query.Where(pb =>
                    pb.ProductId == productId.Value);
            }

            // Apply the warehouse filter when a warehouse is selected.
            if (warehouseId.HasValue && warehouseId.Value > 0)
            {
                query = query.Where(pb =>
                    pb.WarehouseId == warehouseId.Value);
            }

            // Group batches by product and warehouse.
            // Sum the quantities and calculate the total inventory value.
            var valuation = await query
                .GroupBy(pb => new
                {
                    pb.ProductId,
                    ProductNumber = pb.Product!.ProductNumber,
                    ProductName = pb.Product!.Name,
                    pb.WarehouseId,
                    WarehouseName = pb.Warehouse!.Name,
                    PurchasePrice = pb.Product!.PurchasePrice
                })
                .Select(group => new InventoryValuationDto
                {
                    ProductId = group.Key.ProductId,
                    ProductNumber = group.Key.ProductNumber,
                    ProductName = group.Key.ProductName,
                    WarehouseId = group.Key.WarehouseId,
                    WarehouseName = group.Key.WarehouseName,
                    Quantity = group.Sum(pb => pb.Quantity),
                    PurchasePrice = group.Key.PurchasePrice,
                    TotalValue =
                        group.Sum(pb => pb.Quantity) *
                        group.Key.PurchasePrice
                })
                .OrderBy(item => item.ProductName)
                .ThenBy(item => item.WarehouseName)
                .ToListAsync();

            return valuation;
        }

        // END NEW MODIFICATION: Inventory Valuation Report
    }
}
