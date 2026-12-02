
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace WMS.Entities.Products
{
    public class ProductType
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Product type name is required.")]
        [StringLength(100, ErrorMessage = "Product type name cannot exceed 100 characters.")]
        public string Name { get; set; } = string.Empty;

        [StringLength(500)]
        public string? Description { get; set; }

        public bool IsActive { get; set; } = true;

        public ICollection<Product> Products { get; set; } = new List<Product>();
    }
}
