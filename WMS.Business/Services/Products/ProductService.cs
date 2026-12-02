
using Microsoft.EntityFrameworkCore;
using WMS.DataAccess.Context;
using WMS.Entities.Products;

namespace WMS.Business.Services.Products
{
    public class ProductService : IProductService
    {
        private readonly WMSDbContext _context;

        public ProductService(WMSDbContext context)
        {
            _context = context;
        }

        public async Task<List<Product>> GetAllAsync()
        {
            return await _context.Products
                .Include(p => p.Category)
                .Include(p => p.ProductType)
                .Include(p => p.Images)
                .OrderBy(p => p.Name)
                .ToListAsync();
        }

        public async Task<Product?> GetByIdAsync(int id)
        {
            return await _context.Products
                .Include(p => p.Category)
                .Include(p => p.ProductType)
                .Include(p => p.Images)
                .FirstOrDefaultAsync(p => p.Id == id);
        }

        private async Task<string> GenerateProductNumberAsync()
        {
            var sequenceValues = await _context.Database
                .SqlQueryRaw<int>(
                    "SELECT NEXT VALUE FOR dbo.ProductNumberSequence AS [Value]")
                .ToListAsync();

            var sequenceValue = sequenceValues.Single();

            return $"PRD-{sequenceValue:D6}";
        }

        public async Task<Product> CreateAsync(Product product)
        {
            // Check Category
            var categoryExists = await _context.Categories
                .AnyAsync(c => c.Id == product.CategoryId && c.IsActive);

            if (!categoryExists)
            {
                throw new InvalidOperationException(
                    "Selected category does not exist or is inactive.");
            }

            // Check ProductType
            var productTypeExists = await _context.ProductTypes
                .AnyAsync(pt => pt.Id == product.ProductTypeId && pt.IsActive);

            if (!productTypeExists)
            {
                throw new InvalidOperationException(
                    "Selected product type does not exist or is inactive.");
            }

            // Check Barcode
            if (!string.IsNullOrWhiteSpace(product.Barcode))
            {
                product.Barcode = product.Barcode.Trim();

                var barcodeExists = await _context.Products
                    .AnyAsync(p => p.Barcode == product.Barcode);

                if (barcodeExists)
                {
                    throw new InvalidOperationException(
                        "This barcode is already assigned to another product.");
                }
            }

            // Generate Product Number
            product.ProductNumber = await GenerateProductNumberAsync();

            // Add Product
            _context.Products.Add(product);

            // Save Changes
            await _context.SaveChangesAsync();

            return product;
        }

        public async Task UpdateAsync(Product product)
        {
            // Check Product
            var existingProduct = await _context.Products
                .FirstOrDefaultAsync(p => p.Id == product.Id);

            if (existingProduct == null)
            {
                throw new InvalidOperationException(
                    "Product not found.");
            }

            // Check Category
            if (existingProduct.CategoryId != product.CategoryId)
            {
                var categoryExists = await _context.Categories
                    .AnyAsync(c => c.Id == product.CategoryId && c.IsActive);

                if (!categoryExists)
                {
                    throw new InvalidOperationException(
                        "Selected category does not exist or is inactive.");
                }
            }

            // Check ProductType
            if (existingProduct.ProductTypeId != product.ProductTypeId)
            {
                var productTypeExists = await _context.ProductTypes
                    .AnyAsync(pt => pt.Id == product.ProductTypeId && pt.IsActive);

                if (!productTypeExists)
                {
                    throw new InvalidOperationException(
                        "Selected product type does not exist or is inactive.");
                }
            }

            // Check Barcode
            if (!string.IsNullOrWhiteSpace(product.Barcode))
            {
                product.Barcode = product.Barcode.Trim();

                var barcodeExists = await _context.Products
                    .AnyAsync(p =>
                        p.Barcode == product.Barcode &&
                        p.Id != product.Id);

                if (barcodeExists)
                {
                    throw new InvalidOperationException(
                        "This barcode is already assigned to another product.");
                }
            }

            // Update Product
            existingProduct.Name = product.Name;
            existingProduct.Barcode = product.Barcode;
            existingProduct.CategoryId = product.CategoryId;
            existingProduct.ProductTypeId = product.ProductTypeId;
            existingProduct.Description = product.Description;
            existingProduct.PurchasePrice = product.PurchasePrice;
            existingProduct.SalePrice = product.SalePrice;

            // START NEW MODIFICATION: Update Reorder Level

            // Save the minimum stock quantity entered by the user.
            existingProduct.ReorderLevel = product.ReorderLevel;

            // END NEW MODIFICATION: Update Reorder Level

            // Save Changes
            await _context.SaveChangesAsync();
        }

        public async Task<List<Product>> SearchAsync(string? searchTerm)
        {
            var query = _context.Products
                .Include(p => p.Category)
                .Include(p => p.ProductType)
                .Include(p => p.Images)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(searchTerm))
            {
                searchTerm = searchTerm.Trim();

                query = query.Where(p =>
                    p.Name.Contains(searchTerm) ||
                    p.ProductNumber.Contains(searchTerm) ||
                    (p.Barcode != null && p.Barcode.Contains(searchTerm)));
            }

            return await query
                .OrderBy(p => p.Name)
                .ToListAsync();
        }

        public async Task SetActiveStatusAsync(int id, bool isActive)
        {
            var product = await _context.Products
                .FirstOrDefaultAsync(p => p.Id == id);

            if (product == null)
            {
                throw new InvalidOperationException(
                    "Product not found.");
            }

            product.IsActive = isActive;

            await _context.SaveChangesAsync();
        }
    }
}
