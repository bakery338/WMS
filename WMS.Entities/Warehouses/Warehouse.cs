

using System.ComponentModel.DataAnnotations;

namespace WMS.Entities.Warehouses
{
    public class Warehouse
    {
        public int Id { get; set; }

        // START NEW MODIFICATION
        [Required]
        // END NEW MODIFICATION
        [StringLength(20)]
        public string WarehouseCode { get; set; } = string.Empty;

        // START NEW MODIFICATION
        [Required]
        // END NEW MODIFICATION
        [StringLength(100)]
        public string Name { get; set; } = string.Empty;

        [StringLength(100)]
        public string? City { get; set; }

        [StringLength(250)]
        public string? Address { get; set; }

        [StringLength(500)]
        public string? Description { get; set; }

        public bool IsActive { get; set; } = true;

        public DateTime CreatedAt { get; set; } = DateTime.Now;
    }
}