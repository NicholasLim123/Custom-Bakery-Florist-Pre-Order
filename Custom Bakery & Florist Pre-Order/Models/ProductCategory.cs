using System.ComponentModel.DataAnnotations;

namespace Custom_Bakery___Florist_Pre_Order.Models
{
    public class ProductCategory
    {
        [Key]
        public int CategoryID { get; set; }

        [Required]
        [MinLength(3, ErrorMessage = "Minimal length of 3 characters.")]
        public string CategoryName { get => _categoryName; set => _categoryName = value?.Trim() ?? ""; }
        private string _categoryName = "";

        public ICollection<Product> Products { get; set; } = new List<Product>();
    }
}
