using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Query.Internal;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Custom_Bakery___Florist_Pre_Order.Models
{
    public class Product
    {
        [Key]
        public int ProductID { get; set; }

        [ForeignKey(nameof(Category))]
        public int CategoryID { get; set; }
        public ProductCategory Category { get; set; }

        [Required]
        [MinLength(3, ErrorMessage = "Minimal length of 3 characters.")]
        public string ProductName { get => _productName; set => _productName = value?.Trim() ?? ""; }
        private string _productName = "";

        [Required]
        [Precision(18, 2)]
        public decimal Price { get; set; }
        public string? Thumbnail { get; set; }
        public string Description { get; set; } = "";
        public bool IsActive { get; set; } = true;
    }
}
