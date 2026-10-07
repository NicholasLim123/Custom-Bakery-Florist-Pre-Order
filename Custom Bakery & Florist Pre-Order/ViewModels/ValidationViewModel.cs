namespace Custom_Bakery___Florist_Pre_Order.ViewModels
{
    public sealed class ValidationViewModel
    {
        public required string Email { get; set; }
        public string? ErrorMessage { get; set; }
        public bool ShouldSendCode { get; set; }
        public bool Sending { get; set; }
    }
}
