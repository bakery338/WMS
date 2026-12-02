
using Microsoft.EntityFrameworkCore;
using WMS.DataAccess.Context;
using WMS.Entities.Warehouses;

namespace WMS.Business.Services.Warehouses
{
    public class WarehouseService : IWarehouseService
    {
        private readonly WMSDbContext _context;

        public WarehouseService(WMSDbContext context)
        {
            _context = context;
        }

        // Get all warehouses
        public async Task<IEnumerable<Warehouse>> GetAllAsync()
        {
            return await _context.Warehouses
                .OrderBy(w => w.Name)
                .ToListAsync();
        }

        // Get warehouse by ID
        public async Task<Warehouse?> GetByIdAsync(int id)
        {
            return await _context.Warehouses
                .FirstOrDefaultAsync(w => w.Id == id);
        }

        // Create warehouse
        public async Task<bool> CreateAsync(Warehouse warehouse)
        {
            bool codeExists = await _context.Warehouses
                .AnyAsync(w => w.WarehouseCode == warehouse.WarehouseCode);

            if (codeExists)
                return false;

            _context.Warehouses.Add(warehouse);

            return await _context.SaveChangesAsync() > 0;
        }

        // Update warehouse
        public async Task<bool> UpdateAsync(Warehouse warehouse)
        {
            var existingWarehouse = await _context.Warehouses
                .FirstOrDefaultAsync(w => w.Id == warehouse.Id);

            if (existingWarehouse == null)
                return false;

            bool codeExists = await _context.Warehouses
                .AnyAsync(w =>
                    w.WarehouseCode == warehouse.WarehouseCode &&
                    w.Id != warehouse.Id);

            if (codeExists)
                return false;

            existingWarehouse.WarehouseCode = warehouse.WarehouseCode;
            existingWarehouse.Name = warehouse.Name;
            existingWarehouse.City = warehouse.City;
            existingWarehouse.Address = warehouse.Address;
            existingWarehouse.Description = warehouse.Description;

            // START NEW MODIFICATION
            await _context.SaveChangesAsync();

            return true;
            // END NEW MODIFICATION
        }

        // Toggle warehouse status
        public async Task<bool> ToggleStatusAsync(int id)
        {
            var warehouse = await _context.Warehouses
                .FirstOrDefaultAsync(w => w.Id == id);

            if (warehouse == null)
                return false;

            warehouse.IsActive = !warehouse.IsActive;

            return await _context.SaveChangesAsync() > 0;
        }

        // START NEW MODIFICATION
        // Search warehouses by code, name, or city
        public async Task<IEnumerable<Warehouse>> SearchAsync(string searchTerm)
        {
            if (string.IsNullOrWhiteSpace(searchTerm))
            {
                return await GetAllAsync();
            }

            searchTerm = searchTerm.Trim();

            return await _context.Warehouses
                .Where(w =>
                    w.WarehouseCode.Contains(searchTerm) ||
                    w.Name.Contains(searchTerm) ||
                    (w.City != null && w.City.Contains(searchTerm)))
                .OrderBy(w => w.Name)
                .ToListAsync();
        }
        // END NEW MODIFICATION
    }
}
