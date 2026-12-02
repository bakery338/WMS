


using System.ComponentModel.DataAnnotations;

namespace WMS.Web.ViewModels.WarehouseStocks
{
    public class OpeningStockViewModel
    {
        // Product
        [Required(ErrorMessage = "Please select a product.")]
        public int ProductId { get; set; }

        // Warehouse
        [Required(ErrorMessage = "Please select a warehouse.")]
        public int WarehouseId { get; set; }

        // Opening Quantity
        [Required(ErrorMessage = "Please enter the opening quantity.")]
        [Range(
            typeof(decimal),
            "0.001",
            "999999999999999.999",
            ParseLimitsInInvariantCulture = true,
            ErrorMessage = "Quantity must be greater than zero.")]
        public decimal Quantity { get; set; }

        // Batch Number
        [StringLength(50)]
        public string? BatchNumber { get; set; }

        // Manufacture Date
        [DataType(DataType.Date)]
        public DateTime? ManufactureDate { get; set; }

        // Expiry Date
        [DataType(DataType.Date)]
        public DateTime? ExpiryDate { get; set; }

        // Reference Number
        [StringLength(50)]
        public string? ReferenceNumber { get; set; }

        // Notes
        [StringLength(500)]
        public string? Notes { get; set; }

        // Unique key for preventing duplicate submissions
        [Required]
        [StringLength(36)]
        public string OperationKey { get; set; } =
            Guid.NewGuid().ToString();
    }
}
