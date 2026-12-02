
using Microsoft.AspNetCore.Mvc;
using WMS.Business.Services.Warehouses;
using WMS.Entities.Warehouses;

namespace WMS.Web.Controllers
{
    public class WarehousesController : Controller
    {
        private readonly IWarehouseService _warehouseService;

        // START NEW MODIFICATION
        public WarehousesController(IWarehouseService warehouseService)
        {
            _warehouseService = warehouseService;
        }
        // END NEW MODIFICATION

        // START NEW MODIFICATION
        public async Task<IActionResult> Index(string? searchTerm)
        {
            IEnumerable<Warehouse> warehouses;

            if (string.IsNullOrWhiteSpace(searchTerm))
            {
                warehouses = await _warehouseService.GetAllAsync();
            }
            else
            {
                warehouses = await _warehouseService.SearchAsync(searchTerm);
            }

            ViewBag.SearchTerm = searchTerm;

            return View(warehouses);
        }
        // END NEW MODIFICATION

        // START NEW MODIFICATION
        [HttpGet]
        public IActionResult Create()
        {
            return View();
        }
        // END NEW MODIFICATION

        // START NEW MODIFICATION
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Warehouse warehouse)
        {
            if (!ModelState.IsValid)
            {
                return View(warehouse);
            }

            bool result = await _warehouseService.CreateAsync(warehouse);

            if (!result)
            {
                ModelState.AddModelError(
                    "WarehouseCode",
                    "This warehouse code already exists.");

                return View(warehouse);
            }

            TempData["SuccessMessage"] = "Warehouse created successfully.";

            return RedirectToAction(nameof(Index));
        }
        // END NEW MODIFICATION

        // START NEW MODIFICATION
        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var warehouse = await _warehouseService.GetByIdAsync(id);

            if (warehouse == null)
            {
                return NotFound();
            }

            return View(warehouse);
        }
        // END NEW MODIFICATION

        // START NEW MODIFICATION
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Warehouse warehouse)
        {
            if (id != warehouse.Id)
            {
                return BadRequest();
            }

            if (!ModelState.IsValid)
            {
                return View(warehouse);
            }

            bool result = await _warehouseService.UpdateAsync(warehouse);

            if (!result)
            {
                ModelState.AddModelError(
                    "WarehouseCode",
                    "Warehouse not found or warehouse code already exists.");

                return View(warehouse);
            }

            TempData["SuccessMessage"] = "Warehouse updated successfully.";

            return RedirectToAction(nameof(Index));
        }
        // END NEW MODIFICATION

        // START NEW MODIFICATION
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleStatus(int id)
        {
            bool result = await _warehouseService.ToggleStatusAsync(id);

            if (!result)
            {
                return NotFound();
            }

            TempData["SuccessMessage"] = "Warehouse status updated successfully.";

            return RedirectToAction(nameof(Index));
        }
        // END NEW MODIFICATION
    }
}
