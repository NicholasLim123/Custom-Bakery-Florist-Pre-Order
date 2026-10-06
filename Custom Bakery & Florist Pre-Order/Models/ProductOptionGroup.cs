using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Custom_Bakery___Florist_Pre_Order.Models
{
    public class ProductOptionGroup
    {
        [Key]
        public int OptionGroupID { get; set; }

        [ForeignKey(nameof(Category))]
        public int CategoryID { get; set; }
        public ProductCategory Category { get; set; }

        [Required]
        [MinLength(3, ErrorMessage = "Minimal length of 3 characters.")]

        public string GroupName { get => _groupName; set => _groupName = value?.Trim() ?? ""; }
        private string _groupName = "";

        [Required]
        public int MinSelections { get; set; }
        [Required]
        public int MaxSelections { get; set; }

        public ICollection<ProductOption> ProductOptions { get; set; } = new List<ProductOption>();
    }
}
