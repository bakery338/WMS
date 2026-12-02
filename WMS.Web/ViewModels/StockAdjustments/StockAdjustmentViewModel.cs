
using System.ComponentModel.DataAnnotations;
using WMS.Entities.Inventory;

namespace WMS.Web.ViewModels.StockAdjustments
{
    public class StockAdjustmentViewModel
    {
        [Required(ErrorMessage = "Please select a product.")]
        public int ProductId { get; set; }

        [Required(ErrorMessage = "Please select a warehouse.")]
        public int WarehouseId { get; set; }

        // START NEW MODIFICATION
        [Required(ErrorMessage = "Please select adjustment type.")]
        public InventoryMovementType? AdjustmentType { get; set; }
        // END NEW MODIFICATION

      
        [Required(ErrorMessage = "Quantity is required.")]
        [Range(
            typeof(decimal),
            "0.001",
            "999999999999999.999",
            ParseLimitsInInvariantCulture = true,
            ErrorMessage = "Quantity must be greater than zero.")]
        public decimal Quantity { get; set; }


        [StringLength(50)]
        public string? BatchNumber { get; set; }

        [DataType(DataType.Date)]
        public DateTime? ManufactureDate { get; set; }

        [DataType(DataType.Date)]
        public DateTime? ExpiryDate { get; set; }

        [StringLength(100)]
        public string? ReferenceNumber { get; set; }

        [StringLength(500)]
        public string? Notes { get; set; }

        [Required]
        public string OperationKey { get; set; } = Guid.NewGuid().ToString();
    }
}
