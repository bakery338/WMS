
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using System.IO;
using System.Linq;
using WMS.Business.Services.Categories;
using WMS.Business.Services.FileStorage;
using WMS.Business.Services.ProductImages;
using WMS.Business.Services.Products;
using WMS.Business.Services.ProductTypes;
using WMS.Entities.Products;
using WMS.Web.ViewModels;

namespace WMS.Web.Controllers
{
    public class ProductsController : Controller
    {
        private readonly IProductService _productService;
        private readonly ICategoryService _categoryService;
        private readonly IProductTypeService _productTypeService;
        private readonly IProductImageService _productImageService;
        private readonly IFileStorageService _fileStorageService;

        public ProductsController(
            IProductService productService,
            ICategoryService categoryService,
            IProductTypeService productTypeService,
            IProductImageService productImageService,
            IFileStorageService fileStorageService)
        {
            _productService = productService;
            _categoryService = categoryService;
            _productTypeService = productTypeService;
            _productImageService = productImageService;
            _fileStorageService = fileStorageService;
        }

        public async Task<IActionResult> Index(string? searchTerm)
        {
            List<Product> products;

            if (string.IsNullOrWhiteSpace(searchTerm))
            {
                products = await _productService.GetAllAsync();
            }
            else
            {
                products = await _productService.SearchAsync(searchTerm);
            }

            ViewBag.SearchTerm = searchTerm;

            return View(products);
        }

        [HttpGet]
        public async Task<IActionResult> Create()
        {
            ViewBag.Categories = new SelectList(
                await _categoryService.GetActiveAsync(),
                "Id",
                "Name");

            ViewBag.ProductTypes = new SelectList(
                await _productTypeService.GetActiveAsync(),
                "Id",
                "Name");

            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Product product)
        {
            // Check Product Name Length
            var nameLength = product.Name?.Length ?? 0;

            if (nameLength > 150)
            {
                ModelState.AddModelError(
                    nameof(product.Name),
                    "Product name cannot exceed 150 characters.");
            }

            if (!ModelState.IsValid)
            {
                ViewBag.Categories = new SelectList(
                    await _categoryService.GetActiveAsync(),
                    "Id",
                    "Name");

                ViewBag.ProductTypes = new SelectList(
                    await _productTypeService.GetActiveAsync(),
                    "Id",
                    "Name");

                return View(product);
            }

            try
            {
                await _productService.CreateAsync(product);

                return RedirectToAction(nameof(Index));
            }
            catch (InvalidOperationException ex)
            {
                ModelState.AddModelError(string.Empty, ex.Message);

                ViewBag.Categories = new SelectList(
                    await _categoryService.GetActiveAsync(),
                    "Id",
                    "Name");

                ViewBag.ProductTypes = new SelectList(
                    await _productTypeService.GetActiveAsync(),
                    "Id",
                    "Name");

                return View(product);
            }
        }

        // Load Edit Dropdown Lists
        private async Task LoadEditDropdownsAsync(Product product)
        {
            var categories = await _categoryService.GetActiveAsync();

            if (!categories.Any(c => c.Id == product.CategoryId))
            {
                var currentCategory = await _categoryService
                    .GetByIdAsync(product.CategoryId);

                if (currentCategory != null)
                {
                    categories.Add(currentCategory);
                }
            }

            var productTypes = await _productTypeService.GetActiveAsync();

            if (!productTypes.Any(pt => pt.Id == product.ProductTypeId))
            {
                var currentProductType = await _productTypeService
                    .GetByIdAsync(product.ProductTypeId);

                if (currentProductType != null)
                {
                    productTypes.Add(currentProductType);
                }
            }

            ViewBag.Categories = new SelectList(
                categories,
                "Id",
                "Name",
                product.CategoryId);

            ViewBag.ProductTypes = new SelectList(
                productTypes,
                "Id",
                "Name",
                product.ProductTypeId);
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var product = await _productService.GetByIdAsync(id);

            if (product == null)
            {
                return NotFound();
            }

            await LoadEditDropdownsAsync(product);

            return View(product);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Product product)
        {
            if (id != product.Id)
            {
                return BadRequest();
            }

            if (!ModelState.IsValid)
            {
                await LoadEditDropdownsAsync(product);

                return View(product);
            }

            try
            {
                await _productService.UpdateAsync(product);

                return RedirectToAction(nameof(Index));
            }
            catch (InvalidOperationException ex)
            {
                ModelState.AddModelError(string.Empty, ex.Message);

                await LoadEditDropdownsAsync(product);

                return View(product);
            }
        }

        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            var product = await _productService.GetByIdAsync(id);

            if (product == null)
            {
                return NotFound();
            }

            return View(product);
        }

        // Upload Product Images
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UploadImages(
            ProductImageViewModel model)
        {
            var product = await _productService.GetByIdAsync(
                model.ProductId);

            if (product == null)
            {
                return NotFound();
            }

            if (model.Images == null || model.Images.Count == 0)
            {
                TempData["ImageUploadError"] =
                    "Please select at least one image.";

                return RedirectToAction(
                    nameof(Details),
                    new { id = model.ProductId });
            }

            const long maxFileSize = 5 * 1024 * 1024;

            var allowedExtensions = new[]
            {
                ".jpg",
                ".jpeg",
                ".png",
                ".webp"
            };

            // Validate all images before saving any file
            foreach (var file in model.Images)
            {
                if (file.Length == 0 || file.Length > maxFileSize)
                {
                    TempData["ImageUploadError"] =
                        "Each image must be greater than zero and not exceed 5 MB.";

                    return RedirectToAction(
                        nameof(Details),
                        new { id = model.ProductId });
                }

                var extension = Path.GetExtension(file.FileName)
                    .ToLowerInvariant();

                if (!allowedExtensions.Contains(extension) ||
                    !await HasValidImageSignatureAsync(file, extension))
                {
                    TempData["ImageUploadError"] =
                        "One or more files are not valid supported images.";

                    return RedirectToAction(
                        nameof(Details),
                        new { id = model.ProductId });
                }
            }

            // Save validated images
            foreach (var file in model.Images)
            {
                var extension = Path.GetExtension(file.FileName)
                    .ToLowerInvariant();

                string? savedImagePath = null;

                try
                {
                    using var fileStream = file.OpenReadStream();

                    savedImagePath = await _fileStorageService.SaveImageAsync(
                        fileStream,
                        product.ProductNumber,
                        extension);

                    var productImage = new ProductImage
                    {
                        ProductId = product.Id,
                        ImagePath = savedImagePath,
                        CreatedAt = DateTime.Now
                    };

                    await _productImageService.AddAsync(productImage);
                }
                catch
                {
                    // Remove the physical file if database saving fails
                    if (!string.IsNullOrWhiteSpace(savedImagePath))
                    {
                        await _fileStorageService.DeleteImageAsync(
                            savedImagePath);
                    }

                    throw;
                }
            }

            return RedirectToAction(
                nameof(Details),
                new { id = model.ProductId });
        }

        // Check Image File Signature
        private static async Task<bool> HasValidImageSignatureAsync(
            IFormFile file,
            string extension)
        {
            var header = new byte[12];

            using var stream = file.OpenReadStream();

            var bytesRead = 0;

            while (bytesRead < header.Length)
            {
                var read = await stream.ReadAsync(
                    header.AsMemory(bytesRead));

                if (read == 0)
                {
                    break;
                }

                bytesRead += read;
            }

            if (extension == ".jpg" || extension == ".jpeg")
            {
                return bytesRead >= 3 &&
                       header[0] == 0xFF &&
                       header[1] == 0xD8 &&
                       header[2] == 0xFF;
            }

            if (extension == ".png")
            {
                return bytesRead >= 8 &&
                       header[0] == 0x89 &&
                       header[1] == 0x50 &&
                       header[2] == 0x4E &&
                       header[3] == 0x47 &&
                       header[4] == 0x0D &&
                       header[5] == 0x0A &&
                       header[6] == 0x1A &&
                       header[7] == 0x0A;
            }

            if (extension == ".webp")
            {
                return bytesRead >= 12 &&
                       header[0] == 'R' &&
                       header[1] == 'I' &&
                       header[2] == 'F' &&
                       header[3] == 'F' &&
                       header[8] == 'W' &&
                       header[9] == 'E' &&
                       header[10] == 'B' &&
                       header[11] == 'P';
            }

            return false;
        }

        // Set Product Image as Primary
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SetPrimaryImage(
            int productId,
            int imageId)
        {
            // Check if the product exists
            var product = await _productService.GetByIdAsync(productId);

            if (product == null)
            {
                return NotFound();
            }

            // Get the selected image
            var image = await _productImageService.GetByIdAsync(imageId);

            if (image == null)
            {
                return NotFound();
            }

            // Ensure the image belongs to the selected product
            if (image.ProductId != productId)
            {
                return NotFound();
            }

            // Set the selected image as primary
            await _productImageService.SetPrimaryAsync(imageId);

            TempData["ImageUploadSuccess"] =
                "Primary image updated successfully.";

            return RedirectToAction(
                nameof(Details),
                new { id = productId });
        }

        // Delete Product Image
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteImage(
            int productId,
            int imageId)
        {
            // Check if the product exists
            var product = await _productService.GetByIdAsync(productId);

            if (product == null)
            {
                return NotFound();
            }

            // Get the selected image
            var image = await _productImageService.GetByIdAsync(imageId);

            if (image == null)
            {
                return NotFound();
            }

            // Ensure the image belongs to the selected product
            if (image.ProductId != productId)
            {
                return NotFound();
            }

            // Delete the image
            await _productImageService.DeleteAsync(imageId);

            TempData["ImageUploadSuccess"] =
                "Image deleted successfully.";

            return RedirectToAction(
                nameof(Details),
                new { id = productId });
        }


        // Update Product Image Description
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateImageDescription(
            int productId,
            int imageId,
            string? description)
        {
            // Check if the product exists
            var product = await _productService.GetByIdAsync(productId);

            if (product == null)
            {
                return NotFound();
            }

            // Check description length
            if (description?.Length > 500)
            {
                TempData["ImageUploadError"] =
                    "Image description cannot exceed 500 characters.";

                return RedirectToAction(
                    nameof(Details),
                    new { id = productId });
            }

            // Get the selected image
            var image = await _productImageService.GetByIdAsync(imageId);

            if (image == null)
            {
                return NotFound();
            }

            // Ensure the image belongs to the selected product
            if (image.ProductId != productId)
            {
                return NotFound();
            }

            // Update image description
            await _productImageService.UpdateDescriptionAsync(
                imageId,
                description);

            TempData["ImageUploadSuccess"] =
                "Image description updated successfully.";

            return RedirectToAction(
                nameof(Details),
                new { id = productId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SetActiveStatus(int id, bool isActive)
        {
            try
            {
                await _productService.SetActiveStatusAsync(id, isActive);

                return RedirectToAction(nameof(Index));
            }
            catch (InvalidOperationException ex)
            {
                return NotFound(ex.Message);
            }
        }
    }
}
