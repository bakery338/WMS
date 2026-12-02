using WMS.Entities.Users;
using WMS.Entities.Warehouses;

namespace WMS.Entities.UserWarehouses
{
    public class UserWarehouse
    {
        public string UserId { get; set; } = string.Empty;

        public ApplicationUser User { get; set; } = null!;

        public int WarehouseId { get; set; }

        public Warehouse Warehouse { get; set; } = null!;
    }
}