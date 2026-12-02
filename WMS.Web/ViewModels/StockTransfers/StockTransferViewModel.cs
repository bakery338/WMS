


using System.ComponentModel.DataAnnotations;

namespace WMS.Web.ViewModels.StockTransfers
{
    public class StockTransferViewModel
    {
        // المنتج المراد تحويل مخزونه
        [Required(ErrorMessage = "Please select a product.")]
        public int ProductId { get; set; }

        // المستودع الذي سيتم خصم الكمية منه
        [Required(ErrorMessage = "Please select a source warehouse.")]
        public int SourceWarehouseId { get; set; }

        // المستودع الذي ستضاف إليه الكمية
        [Required(ErrorMessage = "Please select a destination warehouse.")]
        public int DestinationWarehouseId { get; set; }

     

        [Required(ErrorMessage = "Quantity is required.")]
        [Range(
            typeof(decimal),
            "0.001",
            "999999999999999.999",
            ParseLimitsInInvariantCulture = true,
            ErrorMessage = "Quantity must be greater than zero.")]
        public decimal Quantity { get; set; }

        // رقم مرجعي اختياري لعملية التحويل
        [StringLength(100)]
        public string? ReferenceNumber { get; set; }

        // ملاحظات إضافية اختيارية
        [StringLength(500)]
        public string? Notes { get; set; }

        // مفتاح فريد لحماية العملية من التكرار عند إعادة الإرسال
        [Required]
        public string OperationKey { get; set; } = Guid.NewGuid().ToString();
    }
}
