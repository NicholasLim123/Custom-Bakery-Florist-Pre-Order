using Custom_Bakery___Florist_Pre_Order.Enums;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Custom_Bakery___Florist_Pre_Order.Models
{
    public class PreOrder
    {
        [Key]
        public int PreOrderID { get; set; }

        [ForeignKey(nameof(Customer))]
        public int CustomerID { get; set; }
        public Customer Customer { get; set; }

        [ForeignKey(nameof(TimeSlot))]
        public int TimeSlotID { get; set; }
        public TimeSlot TimeSlot { get; set; }

        public DeliveryStatus Status { get; set; } = DeliveryStatus.Pending;
        [Required]
        public DateOnly DeliveryDate { get; set; }
        [Required]
        public DateTime OrderDate { get; set; }
        public DateTime? CancelledAt { get; set; }

        public ICollection<PreOrderItem> Products { get; set; } = new List<PreOrderItem>();
    }
}
