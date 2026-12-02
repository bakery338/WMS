


using System.ComponentModel.DataAnnotations;

namespace WMS.Web.ViewModels.WarehouseTransfers
{
    public class WarehouseTransferViewModel
    {
        // المنتج المراد نقل مخزونه.
        [Required(ErrorMessage = "Please select a product.")]
        public int ProductId { get; set; }

        // المستودع الذي سيتم خصم الكمية منه.
        [Required(ErrorMessage = "Please select the source warehouse.")]
        public int SourceWarehouseId { get; set; }

        // المستودع الذي ستضاف إليه الكمية.
        [Required(ErrorMessage = "Please select the destination warehouse.")]
        public int DestinationWarehouseId { get; set; }

        // الكمية المطلوب نقلها، مع السماح بثلاث خانات عشرية.
        [Required(ErrorMessage = "Please enter the transfer quantity.")]
                [Range(
          typeof(decimal),
          "0.001",
          "999999999999999.999",
          ParseLimitsInInvariantCulture = true,
          ErrorMessage = "Quantity must be greater than zero.")]
                public decimal Quantity { get; set; }

        // رقم مرجعي اختياري لعملية النقل.
        [StringLength(50, ErrorMessage = "Reference number cannot exceed 50 characters.")]
        public string? ReferenceNumber { get; set; }

        // ملاحظات إضافية اختيارية.
        [StringLength(500, ErrorMessage = "Notes cannot exceed 500 characters.")]
        public string? Notes { get; set; }

        // مفتاح فريد لمنع تنفيذ عملية النقل نفسها أكثر من مرة.
        [Required]
        public string OperationKey { get; set; } = Guid.NewGuid().ToString();
    }
}
