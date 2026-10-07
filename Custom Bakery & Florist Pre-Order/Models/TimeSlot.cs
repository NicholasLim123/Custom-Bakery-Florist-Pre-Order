using System.ComponentModel.DataAnnotations;

namespace Custom_Bakery___Florist_Pre_Order.Models
{
    public class TimeSlot
    {
        [Key]
        public int TimeSlotID { get; set; }

        [Required]
        [MinLength(3, ErrorMessage = "Minimal length of 3 characters.")]
        public string Name { get => _name; set => _name = value?.Trim() ?? ""; }
        private string _name = "";

        [Required]
        public TimeOnly StartTime { get; set; }
        [Required]
        public TimeOnly EndTime { get; set; }
        [Required]
        [Range(0, 1000)]
        public int DefaultCapacity { get; set; }
        public bool IsActive { get; set; } = false;

        public ICollection<SlotCapacityOverride> SlotOverrides { get; set; } = new List<SlotCapacityOverride>();
        //public ICollection<PreOrder> PreOrders { get; set; } = new List<PreOrder>();
    }
}
