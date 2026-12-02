


using WMS.Entities.Products;

namespace WMS.Business.Services.ProductTypes
{
    public interface IProductTypeService
    {
        Task<List<ProductType>> GetAllAsync();

        Task<List<ProductType>> GetActiveAsync();

        Task<List<ProductType>> SearchAsync(string searchTerm);

        Task<ProductType?> GetByIdAsync(int id);

        Task<bool> ExistsByNameAsync(string name, int? excludeId = null);

        Task<ProductType> CreateAsync(ProductType productType);

        Task<bool> UpdateAsync(ProductType productType);

        Task<bool> SetActiveStatusAsync(int id, bool isActive);
    }
}
