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
        public string GroupName { get; set; }
        [Required]
        public int MinSelections { get; set; }
        [Required]
        public int MaxSelections { get; set; }

        public ICollection<ProductOption> ProductOptions { get; set; } = new List<ProductOption>();
    }
}
