using System.ComponentModel.DataAnnotations;

namespace Custom_Bakery___Florist_Pre_Order.Models
{
    public class ProductCategory
    {
        [Key]
        public int CategoryID { get; set; }
        [Required]
        public string CategoryName { get; set; }

        public ICollection<Product> Products { get; set; } = new List<Product>();
    }
}
