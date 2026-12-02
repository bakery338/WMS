using WMS.Entities.Products;

namespace WMS.Business.Services.Categories
{
    public interface ICategoryService
    {
        Task<List<Category>> GetAllAsync();
        Task<List<Category>> GetActiveAsync();
        Task<List<Category>> SearchAsync(string searchTerm);
        Task<Category?> GetByIdAsync(int id);

        Task<bool> ExistsByNameAsync(string name, int? excludeId = null);

        Task<Category> CreateAsync(Category category);

        Task<bool> UpdateAsync(Category category);

        Task<bool> SetActiveStatusAsync(int id, bool isActive);
    }

}