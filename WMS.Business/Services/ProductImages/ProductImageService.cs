
using Microsoft.EntityFrameworkCore;
using WMS.DataAccess.Context;
using WMS.Entities.Products;
using WMS.Business.Services.FileStorage;

namespace WMS.Business.Services.ProductImages
{
    public class ProductImageService : IProductImageService
    {
        private readonly WMSDbContext _context;
        private readonly IFileStorageService _fileStorageService;

        public ProductImageService(
            WMSDbContext context,
            IFileStorageService fileStorageService)
        {
            _context = context;
            _fileStorageService = fileStorageService;
        }

        public async Task<List<ProductImage>> GetByProductIdAsync(int productId)
        {
            return await _context.ProductImages
                .Where(pi => pi.ProductId == productId)
                .OrderByDescending(pi => pi.IsPrimary)
                .ThenBy(pi => pi.Id)
                .ToListAsync();
        }

        public async Task<ProductImage?> GetByIdAsync(int imageId)
        {
            return await _context.ProductImages
                .FirstOrDefaultAsync(pi => pi.Id == imageId);
        }

        public async Task<ProductImage> AddAsync(ProductImage productImage)
        {
            var productExists = await _context.Products
                .AnyAsync(p => p.Id == productImage.ProductId);

            if (!productExists)
            {
                throw new InvalidOperationException("Product not found.");
            }

            var hasImages = await _context.ProductImages
                .AnyAsync(pi => pi.ProductId == productImage.ProductId);

            productImage.IsPrimary = !hasImages;

            _context.ProductImages.Add(productImage);

            await _context.SaveChangesAsync();

            return productImage;
        }

        public async Task SetPrimaryAsync(int imageId)
        {
            var image = await _context.ProductImages
                .FirstOrDefaultAsync(pi => pi.Id == imageId);

            if (image == null)
            {
                throw new InvalidOperationException("Image not found.");
            }

            var productImages = await _context.ProductImages
                .Where(pi => pi.ProductId == image.ProductId)
                .ToListAsync();

            foreach (var productImage in productImages)
            {
                productImage.IsPrimary = productImage.Id == imageId;
            }

            await _context.SaveChangesAsync();
        }

        public async Task UpdateDescriptionAsync(int imageId, string? description)
        {
            var image = await _context.ProductImages
                .FirstOrDefaultAsync(pi => pi.Id == imageId);

            if (image == null)
            {
                throw new InvalidOperationException("Image not found.");
            }

            image.Description = string.IsNullOrWhiteSpace(description)
                ? null
                : description.Trim();

            await _context.SaveChangesAsync();
        }

        public async Task DeleteAsync(int imageId)
        {
            // Get the image
            var image = await _context.ProductImages
                .FirstOrDefaultAsync(pi => pi.Id == imageId);

            if (image == null)
            {
                throw new InvalidOperationException("Image not found.");
            }

            // Store image information before deletion
            var productId = image.ProductId;
            var imagePath = image.ImagePath;
            var wasPrimary = image.IsPrimary;

            // Remove the image record from database
            _context.ProductImages.Remove(image);

            // If the deleted image was primary,
            // select another image as primary
            if (wasPrimary)
            {
                var nextImage = await _context.ProductImages
                    .Where(pi => pi.ProductId == productId &&
                                 pi.Id != imageId)
                    .OrderBy(pi => pi.Id)
                    .FirstOrDefaultAsync();

                if (nextImage != null)
                {
                    nextImage.IsPrimary = true;
                }
            }

            // Save database changes first
            await _context.SaveChangesAsync();

            // Delete the physical image file
            await _fileStorageService.DeleteImageAsync(imagePath);
        }
    }
}
