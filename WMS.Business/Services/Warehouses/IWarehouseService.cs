
using WMS.Entities.Warehouses;

namespace WMS.Business.Services.Warehouses
{
    public interface IWarehouseService
    {
        Task<IEnumerable<Warehouse>> GetAllAsync();

        Task<Warehouse?> GetByIdAsync(int id);

        Task<bool> CreateAsync(Warehouse warehouse);

        Task<bool> UpdateAsync(Warehouse warehouse);

        Task<bool> ToggleStatusAsync(int id);

        // START NEW MODIFICATION
        Task<IEnumerable<Warehouse>> SearchAsync(string searchTerm);
        // END NEW MODIFICATION
    }
}
