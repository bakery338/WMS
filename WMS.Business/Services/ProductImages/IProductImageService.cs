
using WMS.Entities.Products;

namespace WMS.Business.Services.ProductImages
{
    public interface IProductImageService
    {
        Task<List<ProductImage>> GetByProductIdAsync(int productId);

        Task<ProductImage?> GetByIdAsync(int imageId);

        Task<ProductImage> AddAsync(ProductImage productImage);

        Task SetPrimaryAsync(int imageId);

        Task UpdateDescriptionAsync(int imageId, string? description);

        Task DeleteAsync(int imageId);
    }
}
