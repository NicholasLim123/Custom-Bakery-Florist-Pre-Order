namespace Custom_Bakery___Florist_Pre_Order.ViewModels
{
    public class DeliverySlotViewModel
    {
        public int TimeSlotID { get; set; }

        public string Name { get; set; }

        public TimeOnly StartTime { get; set; }

        public TimeOnly EndTime { get; set; }

        public int Capacity { get; set; }

        public int OrdersTaken { get; set; }

        public bool IsFull => OrdersTaken >= Capacity;

        public int Remaining => Math.Max(Capacity - OrdersTaken, 0);
    }
}
