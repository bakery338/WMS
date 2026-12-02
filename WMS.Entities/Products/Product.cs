
using System.ComponentModel.DataAnnotations;

namespace WMS.Entities.Products
{
    public class Product
    {
        public int Id { get; set; }

        [StringLength(50)]
        public string ProductNumber { get; set; } = string.Empty;

        [Required(ErrorMessage = "ProductNameRequired")]
        [StringLength(150, ErrorMessage = "ProductNameMaxLength")]
        public string Name { get; set; } = string.Empty;

        [StringLength(50)]
        public string? Barcode { get; set; }

        [Display(Name = "Category")]
        public int CategoryId { get; set; }

        public Category? Category { get; set; }

        [Display(Name = "ProductType")]
        public int ProductTypeId { get; set; }

        public ProductType? ProductType { get; set; }

        [StringLength(500)]
        public string? Description { get; set; }

        [Display(Name = "PurchasePrice")]
        [Range(typeof(decimal), "0", "9999999999999999.99",
            ParseLimitsInInvariantCulture = true)]
        public decimal PurchasePrice { get; set; }

        [Display(Name = "SalePrice")]
        [Range(typeof(decimal), "0", "9999999999999999.99",
            ParseLimitsInInvariantCulture = true)]
        public decimal SalePrice { get; set; }

        [Display(Name = "ReorderLevel")]
        [Range(typeof(decimal), "0", "999999999999999.999",
            ParseLimitsInInvariantCulture = true)]
        public decimal ReorderLevel { get; set; } = 0;

        public bool IsActive { get; set; } = true;

        public DateTime CreatedAt { get; set; } = DateTime.Now;

        public int? CreatedByUserId { get; set; }

        public ICollection<ProductImage> Images { get; set; } = new List<ProductImage>();
    }
}
