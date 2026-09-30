using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Custom_Bakery___Florist_Pre_Order.Models
{
    public class ProductOption
    {
        [Key]
        public int OptionID { get; set; }

        [ForeignKey(nameof(ProductOptionGroup))]
        public int OptionGroupID { get; set; }
        public ProductOptionGroup ProductOptionGroup { get; set; }

        [Required]
        public string OptionName { get; set; }
        [Required]
        [Precision(18, 2)]
        public decimal Price { get; set; }
    }
}
