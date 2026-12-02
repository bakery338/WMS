using Microsoft.EntityFrameworkCore;
using WMS.DataAccess.Context;
using WMS.Entities.Products;

namespace WMS.Business.Services.Categories
{
    public class CategoryService : ICategoryService
    {
        private readonly WMSDbContext _context;

        // Constructor
        public CategoryService(WMSDbContext context)
        {
            _context = context;
        }
        // Method to get all categories
        public async Task<List<Category>> GetAllAsync()
        {
            return await _context.Categories.ToListAsync();
        }
        public async Task<List<Category>> GetActiveAsync()
        {
            return await _context.Categories
                .Where(c => c.IsActive)
                .ToListAsync();
        }

        public async Task<List<Category>> SearchAsync(string searchTerm)
        {
            if (string.IsNullOrWhiteSpace(searchTerm))
            {
                return await _context.Categories.ToListAsync();
            }

            searchTerm = searchTerm.Trim();

            return await _context.Categories
                .Where(c => c.Name.Contains(searchTerm))
                .ToListAsync();
        }
        public async Task<Category?> GetByIdAsync(int id)
        {
            return await _context.Categories.FindAsync(id);
        }
        public async Task<bool> ExistsByNameAsync(string name, int? excludeId = null)
        {
            return await _context.Categories
                .AnyAsync(c => c.Name == name && c.Id != excludeId);
        }
        public async Task<Category> CreateAsync(Category category)
        {
            if (string.IsNullOrWhiteSpace(category.Name))
            {
                throw new ArgumentException("Category name is required.");
            }

            category.Name = category.Name.Trim();

            if (await ExistsByNameAsync(category.Name))
            {
                throw new InvalidOperationException("Category name already exists.");
            }

            category.IsActive = true;
            category.CreatedAt = DateTime.Now;

            await _context.Categories.AddAsync(category);
            await _context.SaveChangesAsync();

            return category;
        }

        public async Task<bool> UpdateAsync(Category category)
        {
            if (string.IsNullOrWhiteSpace(category.Name))
            {
                throw new ArgumentException("Category name is required.");
            }

            category.Name = category.Name.Trim();

            var existingCategory = await _context.Categories.FindAsync(category.Id);

            if (existingCategory == null)
            {
                return false;
            }

            if (await ExistsByNameAsync(category.Name, category.Id))
            {
                throw new InvalidOperationException("Category name already exists.");
            }

            existingCategory.Name = category.Name;
            existingCategory.Description = category.Description;

            await _context.SaveChangesAsync();

            return true;
        }
        public async Task<bool> SetActiveStatusAsync(int id, bool isActive)
        {
            var category = await _context.Categories.FindAsync(id);

            if (category == null)
            {
                return false;
            }

            category.IsActive = isActive;

            await _context.SaveChangesAsync();

            return true;
        }

    }
}