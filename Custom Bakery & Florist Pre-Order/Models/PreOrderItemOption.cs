using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Runtime.CompilerServices;

namespace Custom_Bakery___Florist_Pre_Order.Models
{
    public class PreOrderItemOption
    {
        [Key]
        public int ID { get; set; }

        [ForeignKey(nameof(PreOrderItem))]
        public int PreOrderItemID { get; set; }
        public PreOrderItem PreOrderItem { get; set; }

        [ForeignKey(nameof(ProductOption))]
        public int OptionID { get; set; }
        public ProductOption ProductOption { get; set; }

        // snapshot
        [Precision(18, 2)]
        public decimal? BasePrice { get; set; }
        public string OptionName { get; set; } = "";
    }
}
