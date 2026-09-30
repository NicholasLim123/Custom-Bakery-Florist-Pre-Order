using Microsoft.EntityFrameworkCore;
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
        public string ProductName { get; set; }
        [Required]
        [Precision(18, 2)]
        public decimal Price { get; set; }
        public string? Thumbnail { get; set; }
    }
}
