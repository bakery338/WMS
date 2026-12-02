using Microsoft.AspNetCore.Mvc;
using WMS.Business.Services.ProductTypes;
using WMS.Entities.Products;
namespace WMS.Web.Controllers
{
    public class ProductTypesController : Controller
    {
        private readonly IProductTypeService _productTypeService;

        // Constructor injection for the product type service
        public ProductTypesController(IProductTypeService productTypeService)
        {
            _productTypeService = productTypeService;
        }

        public async Task<IActionResult> Index(string? searchTerm)
        {
            var productTypes = await _productTypeService.SearchAsync(
                searchTerm ?? string.Empty
            );

            ViewBag.SearchTerm = searchTerm;

            return View(productTypes);
        }

        [HttpGet]
        public IActionResult Create()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(ProductType productType)
        {
            if (!ModelState.IsValid)
            {
                return View(productType);
            }

            try
            {
                await _productTypeService.CreateAsync(productType);
            }
            catch (InvalidOperationException ex)
            {
                ModelState.AddModelError(nameof(ProductType.Name), ex.Message);
                return View(productType);
            }

            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var productType = await _productTypeService.GetByIdAsync(id);

            if (productType == null)
            {
                return NotFound();
            }

            return View(productType);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, ProductType productType)
        {
            if (id != productType.Id)
            {
                return BadRequest();
            }

            if (!ModelState.IsValid)
            {
                return View(productType);
            }

            try
            {
                var result = await _productTypeService.UpdateAsync(productType);

                if (!result)
                {
                    return NotFound();
                }
            }
            catch (InvalidOperationException ex)
            {
                ModelState.AddModelError(nameof(ProductType.Name), ex.Message);
                return View(productType);
            }

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleStatus(int id)
        {
            var productType = await _productTypeService.GetByIdAsync(id);

            if (productType == null)
            {
                return NotFound();
            }

            await _productTypeService.SetActiveStatusAsync(
                id,
                !productType.IsActive
            );

            return RedirectToAction(nameof(Index));
        }


    }
}
