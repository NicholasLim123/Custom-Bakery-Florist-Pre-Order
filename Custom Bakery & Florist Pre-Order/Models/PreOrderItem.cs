using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Custom_Bakery___Florist_Pre_Order.Models
{
    public class PreOrderItem
    {
        [Key]
        public int PreOrderItemID { get; set; }

        [ForeignKey(nameof(PreOrder))]
        public int PreOrderID { get; set; }
        public PreOrder PreOrder { get; set; }

        [ForeignKey(nameof(Product))]
        public int ProductID { get; set; }
        public Product Product { get; set; }

        // snapshot
        [Precision(18, 2)]
        public decimal? BasePrice { get; set; }
        [Range(1, 99)]
        public int Quantity { get; set; } = 1;
        public string ProductName { get; set; } = "";

        public ICollection<PreOrderItemOption> Options { get; set; } = new List<PreOrderItemOption>();
    }
}
