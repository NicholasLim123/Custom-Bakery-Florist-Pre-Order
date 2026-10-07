using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Custom_Bakery___Florist_Pre_Order.Models
{
    public class SlotCapacityOverride
    {
        [Key]
        public int ID { get; set; }

        [ForeignKey(nameof(TimeSlot))]
        public int TimeSlotID { get; set; }
        public TimeSlot TimeSlot { get; set; }

        [Required]
        public DateOnly Date { get; set; }
        [Required]
        [Range(0, 1000)]
        public int Capacity { get; set; }
    }
}
