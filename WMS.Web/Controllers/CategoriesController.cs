using Microsoft.AspNetCore.Mvc;
using WMS.Business.Services.Categories;
using WMS.Entities.Products;

namespace WMS.Web.Controllers
{
    public class CategoriesController : Controller
    {
        private readonly ICategoryService _categoryService;

        public CategoriesController(ICategoryService categoryService)
        {
            _categoryService = categoryService;
        }

        public async Task<IActionResult> Index(string? searchTerm)
        {
            var categories = await _categoryService.SearchAsync(
                searchTerm ?? string.Empty
            );

            ViewBag.SearchTerm = searchTerm;

            return View(categories);
        }

        [HttpGet]
        public IActionResult Create()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Category category)
        {
            if (!ModelState.IsValid)
            {
                return View(category);
            }

            try
            {
                await _categoryService.CreateAsync(category);
            }
            catch (InvalidOperationException ex)
            {
                ModelState.AddModelError(nameof(Category.Name), ex.Message);
                return View(category);
            }
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var category = await _categoryService.GetByIdAsync(id);

            if (category == null)
            {
                return NotFound();
            }

            return View(category);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Category category)
        {
            if (id != category.Id)
            {
                return BadRequest();
            }

            if (!ModelState.IsValid)
            {
                return View(category);
            }

            try
            {
                var result = await _categoryService.UpdateAsync(category);

                if (!result)
                {
                    return NotFound();
                }
            }
            catch (InvalidOperationException ex)
            {
                ModelState.AddModelError(nameof(Category.Name), ex.Message);
                return View(category);
            }

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleStatus(int id)
        {
            var category = await _categoryService.GetByIdAsync(id);

            if (category == null)
            {
                return NotFound();
            }

            await _categoryService.SetActiveStatusAsync(
                id,
                !category.IsActive
            );

            return RedirectToAction(nameof(Index));
        }
    }
}