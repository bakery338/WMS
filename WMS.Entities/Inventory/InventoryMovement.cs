

using System.ComponentModel.DataAnnotations;
using WMS.Entities.Batches;

namespace WMS.Entities.Inventory
{
    public enum InventoryMovementType
    {
        Purchase = 1,
        Sale = 2,
        Transfer = 3,
        ReturnIn = 4,
        ReturnOut = 5,
        AdjustmentIn = 6,
        AdjustmentOut = 7,
        OpeningBalance = 8
    }

    public class InventoryMovement
    {
        public int Id { get; set; }

        public InventoryMovementType MovementType { get; set; }

        public int? FromProductBatchId { get; set; }
        public ProductBatch? FromProductBatch { get; set; }

        public int? ToProductBatchId { get; set; }
        public ProductBatch? ToProductBatch { get; set; }

        [Range(typeof(decimal), "0.001", "999999999999999.999")]
        public decimal Quantity { get; set; }

        public DateTime MovementDate { get; set; } = DateTime.Now;

        [StringLength(50)]
        public string? ReferenceNumber { get; set; }

        [StringLength(500)]
        public string? Notes { get; set; }

        public int? CreatedByUserId { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.Now;

        // START NEW MODIFICATION
        // Unique key to prevent duplicate operations
        [Required]
        [StringLength(36)]
        public string OperationKey { get; set; } = Guid.NewGuid().ToString();
        // END NEW MODIFICATION
    }
}
