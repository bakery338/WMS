
using Microsoft.EntityFrameworkCore;
using WMS.DataAccess.Context;
using WMS.Entities.Products;

namespace WMS.Business.Services.ProductTypes
{
    public class ProductTypeService : IProductTypeService
    {
        private readonly WMSDbContext _context;

        public ProductTypeService(WMSDbContext context)
        {
            _context = context;
        }


        public async Task<List<ProductType>> GetAllAsync()
        {
            return await _context.ProductTypes.ToListAsync();
        }

        public async Task<List<ProductType>> GetActiveAsync()
        {
            return await _context.ProductTypes
                .Where(pt => pt.IsActive)
                .ToListAsync();
        }

        public async Task<List<ProductType>> SearchAsync(string searchTerm)
        {
            if (string.IsNullOrWhiteSpace(searchTerm))
            {
                return await _context.ProductTypes.ToListAsync();
            }

            searchTerm = searchTerm.Trim();

            return await _context.ProductTypes
                .Where(pt => pt.Name.Contains(searchTerm))
                .ToListAsync();
        }

        public async Task<ProductType?> GetByIdAsync(int id)
        {
            return await _context.ProductTypes.FindAsync(id);
        }

        public async Task<bool> ExistsByNameAsync(string name, int? excludeId = null)
        {
            return await _context.ProductTypes
                .AnyAsync(pt => pt.Name == name && pt.Id != excludeId);
        }

        public async Task<ProductType> CreateAsync(ProductType productType)
        {
            if (string.IsNullOrWhiteSpace(productType.Name))
            {
                throw new ArgumentException("Product type name is required.");
            }

            productType.Name = productType.Name.Trim();

            if (await ExistsByNameAsync(productType.Name))
            {
                throw new InvalidOperationException("Product type name already exists.");
            }

            productType.IsActive = true;

            await _context.ProductTypes.AddAsync(productType);
            await _context.SaveChangesAsync();

            return productType;
        }

        public async Task<bool> UpdateAsync(ProductType productType)
        {
            if (string.IsNullOrWhiteSpace(productType.Name))
            {
                throw new ArgumentException("Product type name is required.");
            }

            productType.Name = productType.Name.Trim();

            var existingProductType = await _context.ProductTypes
                .FindAsync(productType.Id);

            if (existingProductType == null)
            {
                return false;
            }

            if (await ExistsByNameAsync(productType.Name, productType.Id))
            {
                throw new InvalidOperationException("Product type name already exists.");
            }

            existingProductType.Name = productType.Name;
            existingProductType.Description = productType.Description;

            await _context.SaveChangesAsync();

            return true;
        }

        public async Task<bool> SetActiveStatusAsync(int id, bool isActive)
        {
            var productType = await _context.ProductTypes.FindAsync(id);

            if (productType == null)
            {
                return false;
            }

            productType.IsActive = isActive;

            await _context.SaveChangesAsync();

            return true;
        }


    }
}
