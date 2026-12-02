
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WMS.Business.Services.WarehouseStocks;
using WMS.DataAccess.Context;
using WMS.Entities.Inventory;

namespace WMS.Web.Controllers
{
    public class DashboardController : Controller
    {
        // Database context used to access WMS database tables.
        private readonly WMSDbContext _context;

        // Service used to retrieve warehouse stock and movement data.
        private readonly IWarehouseStockService _warehouseStockService;

        // Constructor: receives required dependencies through Dependency Injection.
        public DashboardController(
            WMSDbContext context,
            IWarehouseStockService warehouseStockService)
        {
            _context = context;
            _warehouseStockService = warehouseStockService;
        }

        // Displays the dashboard with real statistics from the database.
        public async Task<IActionResult> Index()
        {
            // Count all products in the database.
            ViewBag.TotalProducts = await _context.Products.CountAsync();

            // Count all warehouses in the database.
            ViewBag.TotalWarehouses = await _context.Warehouses.CountAsync();

            // Count all categories in the database.
            ViewBag.TotalCategories = await _context.Categories.CountAsync();

            // Count all product types in the database.
            ViewBag.TotalProductTypes = await _context.ProductTypes.CountAsync();


            // START NEW MODIFICATION: Inventory Statistics

            // Get active batches that currently have available stock.
            var activeStockBatches = _context.ProductBatches
                .AsNoTracking()
                .Where(batch =>
                    batch.IsActive &&
                    batch.Quantity > 0);

            // Calculate the total available stock quantity.
            ViewBag.TotalStockQuantity = await activeStockBatches
                .SumAsync(batch => batch.Quantity);

            // Calculate the total inventory value using the current
            // purchase price of each product.
            ViewBag.TotalInventoryValue = await activeStockBatches
                .SumAsync(batch =>
                    batch.Quantity * batch.Product!.PurchasePrice);

            // Count distinct products that have available stock.
            ViewBag.ProductsWithStock = await activeStockBatches
                .Select(batch => batch.ProductId)
                .Distinct()
                .CountAsync();

            // END NEW MODIFICATION: Inventory Statistics


            // START NEW MODIFICATION: Warehouse Inventory Summary

            // Retrieve all warehouses and calculate their inventory statistics.
            // Each warehouse is included, even if it currently has no stock.
            var warehouseInventorySummary = await _context.Warehouses
                .AsNoTracking()
                .OrderBy(warehouse => warehouse.Name)
                .Select(warehouse => new
                {
                    // Warehouse identification information.
                    warehouse.Id,
                    warehouse.WarehouseCode,
                    warehouse.Name,

                    // Count distinct products with available stock
                    // in this warehouse.
                    ProductsWithStock = _context.ProductBatches
                        .Where(batch =>
                            batch.WarehouseId == warehouse.Id &&
                            batch.IsActive &&
                            batch.Quantity > 0)
                        .Select(batch => batch.ProductId)
                        .Distinct()
                        .Count(),

                    // Calculate the total available quantity
                    // across all active batches in this warehouse.
                    TotalQuantity = _context.ProductBatches
                        .Where(batch =>
                            batch.WarehouseId == warehouse.Id &&
                            batch.IsActive &&
                            batch.Quantity > 0)
                        .Sum(batch => (decimal?)batch.Quantity) ?? 0m,

                    // Calculate inventory value using the current
                    // purchase price of each product.
                    TotalValue = _context.ProductBatches
                        .Where(batch =>
                            batch.WarehouseId == warehouse.Id &&
                            batch.IsActive &&
                            batch.Quantity > 0)
                        .Sum(batch =>
                            (decimal?)(batch.Quantity *
                                batch.Product!.PurchasePrice)) ?? 0m
                })
                .ToListAsync();

            // Send warehouse inventory statistics to the Dashboard view.
            ViewBag.WarehouseInventorySummary = warehouseInventorySummary;

            // END NEW MODIFICATION: Warehouse Inventory Summary


            // START NEW MODIFICATION: Recent Inventory Movements

            // Retrieve inventory movements with their related product
            // and warehouse information.
            var allMovements = await _warehouseStockService
                .GetAllMovementsAsync();

            // Keep only the five most recent inventory movements.
            ViewBag.RecentMovements = allMovements
                .Take(5)
                .ToList();

            // END NEW MODIFICATION: Recent Inventory Movements


            // START NEW MODIFICATION: Stock Alerts

            // Retrieve active products and calculate their current stock
            // by summing all active batches across every warehouse.
            var stockAlerts = await _context.Products
                .AsNoTracking()
                .Where(product => product.IsActive)
                .Select(product => new
                {
                    // Product identification information.
                    product.Id,
                    product.ProductNumber,
                    product.Name,

                    // Minimum stock quantity configured for this product.
                    product.ReorderLevel,

                    // Calculate the total available quantity across warehouses.
                    CurrentQuantity = _context.ProductBatches
                        .Where(batch =>
                            batch.ProductId == product.Id &&
                            batch.IsActive &&
                            batch.Quantity > 0)
                        .Sum(batch => (decimal?)batch.Quantity) ?? 0m
                })
                .Where(product =>
                    // Out of stock: no available quantity.
                    product.CurrentQuantity <= 0 ||

                    // Low stock: quantity is positive but does not exceed
                    // the configured reorder level.
                    (product.ReorderLevel > 0 &&
                     product.CurrentQuantity <= product.ReorderLevel))
                .OrderBy(product =>
                    // Show out-of-stock products before low-stock products.
                    product.CurrentQuantity <= 0 ? 0 : 1)
                .ThenBy(product => product.Name)
                .ToListAsync();

            // Send all stock alerts to the Dashboard view.
            ViewBag.StockAlerts = stockAlerts;

            // Count products that have completely run out of stock.
            ViewBag.OutOfStockCount = stockAlerts
                .Count(product => product.CurrentQuantity <= 0);

            // Count products whose stock is low but still available.
            ViewBag.LowStockCount = stockAlerts
                .Count(product => product.CurrentQuantity > 0);

            // END NEW MODIFICATION: Stock Alerts


            // START NEW MODIFICATION: Inventory Movement Chart

            // Get today's date without the time component.
            var today = DateTime.Today;

            // Define the chart period: today and the previous six days.
            var startDate = today.AddDays(-6);

            // Use tomorrow as the exclusive end date.
            // This ensures that all movements recorded today are included.
            var endDate = today.AddDays(1);

            // Define movement types that increase the system's stock.
            var incomingMovementTypes = new[]
            {
                InventoryMovementType.Purchase,
                InventoryMovementType.ReturnIn,
                InventoryMovementType.AdjustmentIn,
                InventoryMovementType.OpeningBalance
            };

            // Define movement types that decrease the system's stock.
            var outgoingMovementTypes = new[]
            {
                InventoryMovementType.Sale,
                InventoryMovementType.ReturnOut,
                InventoryMovementType.AdjustmentOut
            };

            // Retrieve daily totals grouped by date and movement type.
            // Grouping is performed in the database to reduce returned data.
            var dailyMovementTotals = await _context.InventoryMovements
                .AsNoTracking()
                .Where(movement =>
                    movement.MovementDate >= startDate &&
                    movement.MovementDate < endDate)
                .GroupBy(movement => new
                {
                    MovementDate = movement.MovementDate.Date,
                    movement.MovementType
                })
                .Select(group => new
                {
                    Date = group.Key.MovementDate,
                    MovementType = group.Key.MovementType,
                    TotalQuantity = group.Sum(movement => movement.Quantity)
                })
                .ToListAsync();

            // Create a list containing all seven dates.
            // Including every date ensures that days without movements show zero.
            var chartDays = Enumerable.Range(0, 7)
                .Select(day => startDate.AddDays(day))
                .ToList();

            // Prepare date labels for the chart.
            ViewBag.MovementChartLabels = chartDays
                .Select(day => day.ToString("dd/MM"))
                .ToArray();

            // Calculate incoming quantities for each day.
            ViewBag.IncomingQuantities = chartDays
                .Select(day => dailyMovementTotals
                    .Where(item =>
                        item.Date == day &&
                        incomingMovementTypes.Contains(item.MovementType))
                    .Sum(item => item.TotalQuantity))
                .ToArray();

            // Calculate outgoing quantities for each day.
            ViewBag.OutgoingQuantities = chartDays
                .Select(day => dailyMovementTotals
                    .Where(item =>
                        item.Date == day &&
                        outgoingMovementTypes.Contains(item.MovementType))
                    .Sum(item => item.TotalQuantity))
                .ToArray();

            // END NEW MODIFICATION: Inventory Movement Chart


            // Send statistics, warehouse summary, alerts, chart data,
            // and recent movements to the Dashboard view.
            return View();
        }
    }
}
