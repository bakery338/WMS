

using Microsoft.AspNetCore.Mvc;
using WMS.Business.Services.WarehouseStocks;
using WMS.Business.Services.Warehouses;
using WMS.Business.Services.Products;
using WMS.Web.ViewModels.WarehouseTransfers;

namespace WMS.Web.Controllers
{
    public class WarehouseTransfersController : Controller
    {
        // Services used by the controller.
        private readonly IWarehouseStockService _warehouseStockService;
        private readonly IWarehouseService _warehouseService;
        private readonly IProductService _productService;

        // Constructor: inject required services.
        public WarehouseTransfersController(
            IWarehouseStockService warehouseStockService,
            IWarehouseService warehouseService,
            IProductService productService)
        {
            _warehouseStockService = warehouseStockService;
            _warehouseService = warehouseService;
            _productService = productService;
        }

        // START NEW MODIFICATION: Display Warehouse Transfer Form

        // GET: WarehouseTransfers/Create
        // Display the warehouse transfer form.
        [HttpGet]
        public async Task<IActionResult> Create()
        {
            // Create a new view model with a unique operation key.
            var model = new WarehouseTransferViewModel
            {
                OperationKey = Guid.NewGuid().ToString()
            };

            // Load active products and warehouses.
            await LoadCreateDropdownsAsync();

            return View(model);
        }

        // END NEW MODIFICATION: Display Warehouse Transfer Form


        // START NEW MODIFICATION: Process Warehouse Transfer

        // POST: WarehouseTransfers/Create
        // Receive and process the warehouse transfer form.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            WarehouseTransferViewModel model)
        {
            // Prevent transferring stock to the same warehouse.
            if (model.SourceWarehouseId == model.DestinationWarehouseId)
            {
                ModelState.AddModelError(
                    nameof(model.DestinationWarehouseId),
                    "Source and destination warehouses must be different.");
            }

            // Check all model validation rules.
            if (!ModelState.IsValid)
            {
                await LoadCreateDropdownsAsync();
                return View(model);
            }

            try
            {
                // Execute the transfer through the business service.
                await _warehouseStockService.TransferStockAsync(
                    model.ProductId,
                    model.SourceWarehouseId,
                    model.DestinationWarehouseId,
                    model.Quantity,
                    model.ReferenceNumber,
                    model.Notes,
                    model.OperationKey);

                // Display success message after successful transfer.
                TempData["SuccessMessage"] =
                    "Warehouse transfer has been completed successfully.";

                return RedirectToAction("Index", "WarehouseStocks");
            }
            catch (InvalidOperationException ex)
            {
                // Display business validation errors.
                ModelState.AddModelError(string.Empty, ex.Message);

                // Reload dropdowns before returning the form.
                await LoadCreateDropdownsAsync();

                return View(model);
            }
        }

        // END NEW MODIFICATION: Process Warehouse Transfer


        // START NEW MODIFICATION: Load Dropdown Data

        // Load active products and warehouses for the form.
        private async Task LoadCreateDropdownsAsync()
        {
            // Retrieve active products.
            var products = await _productService.GetAllAsync();

            ViewBag.Products = products
                .Where(p => p.IsActive)
                .OrderBy(p => p.Name)
                .ToList();

            // Retrieve active warehouses.
            var warehouses = await _warehouseService.GetAllAsync();

            ViewBag.Warehouses = warehouses
                .Where(w => w.IsActive)
                .OrderBy(w => w.Name)
                .ToList();
        }

        // END NEW MODIFICATION: Load Dropdown Data
    }
}
