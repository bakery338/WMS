
using Microsoft.AspNetCore.Mvc;
using WMS.Business.Services.WarehouseStocks;
using WMS.Business.Services.Warehouses;
using WMS.Business.Services.Products;
using WMS.Web.ViewModels.WarehouseStocks;

namespace WMS.Web.Controllers
{
    public class WarehouseStocksController : Controller
    {
        private readonly IWarehouseStockService _warehouseStockService;
        private readonly IWarehouseService _warehouseService;
        private readonly IProductService _productService;

        public WarehouseStocksController(
            IWarehouseStockService warehouseStockService,
            IWarehouseService warehouseService,
            IProductService productService)
        {
            _warehouseStockService = warehouseStockService;
            _warehouseService = warehouseService;
            _productService = productService;
        }

        // Display warehouse stocks
        public async Task<IActionResult> Index(
            string? searchTerm,
            int? warehouseId)
        {
            ViewBag.Warehouses =
                await _warehouseService.GetAllAsync();

            var stocks = await _warehouseStockService.SearchAsync(
                searchTerm,
                warehouseId);

            ViewBag.SearchTerm = searchTerm;
            ViewBag.SelectedWarehouseId = warehouseId;

            return View(stocks);
        }

        // START NEW MODIFICATION
        // Display warehouse stock details
        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            var stock = await _warehouseStockService.GetByIdAsync(id);

            if (stock == null)
            {
                return NotFound();
            }

            var model = new WarehouseStockDetailsViewModel
            {
                Stock = stock,

                Batches = await _warehouseStockService
                    .GetBatchesByProductAndWarehouseAsync(
                        stock.ProductId,
                        stock.WarehouseId),

                Movements = await _warehouseStockService
                    .GetMovementsByProductAndWarehouseAsync(
                        stock.ProductId,
                        stock.WarehouseId)
            };

            return View(model);
        }
        // END NEW MODIFICATION

        // START NEW MODIFICATION
        // Display opening stock form
        [HttpGet]
        public async Task<IActionResult> Create()
        {
            var model = new OpeningStockViewModel
            {
                OperationKey = Guid.NewGuid().ToString()
            };

            await LoadCreateDropdownsAsync();

            return View(model);
        }

        // Process opening stock form
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            OpeningStockViewModel model)
        {
            if (!ModelState.IsValid)
            {
                await LoadCreateDropdownsAsync();
                return View(model);
            }

            try
            {
                await _warehouseStockService.AddOpeningStockAsync(
                    model.ProductId,
                    model.WarehouseId,
                    model.Quantity,
                    model.BatchNumber,
                    model.ManufactureDate,
                    model.ExpiryDate,
                    model.ReferenceNumber,
                    model.Notes,
                    model.OperationKey);

                TempData["SuccessMessage"] =
                    "Opening stock has been added successfully.";

                return RedirectToAction(nameof(Index));
            }
            catch (InvalidOperationException ex)
            {
                ModelState.AddModelError(string.Empty, ex.Message);

                await LoadCreateDropdownsAsync();

                return View(model);
            }
        }

        // Load active products and warehouses
        private async Task LoadCreateDropdownsAsync()
        {
            var products = await _productService.GetAllAsync();

            ViewBag.Products = products
                .Where(p => p.IsActive)
                .OrderBy(p => p.Name)
                .ToList();

            var warehouses = await _warehouseService.GetAllAsync();

            ViewBag.Warehouses = warehouses
                .Where(w => w.IsActive)
                .OrderBy(w => w.Name)
                .ToList();
        }
        // END NEW MODIFICATION
    }
}
