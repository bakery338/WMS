using WMS.Entities.Products;

namespace WMS.Business.Services.Products
{
    public interface IProductService
    {
        Task<List<Product>> GetAllAsync();

        Task<Product?> GetByIdAsync(int id);

        Task<Product> CreateAsync(Product product);

        Task UpdateAsync(Product product);

        Task<List<Product>> SearchAsync(string? searchTerm);

        Task SetActiveStatusAsync(int id, bool isActive);
    }
}