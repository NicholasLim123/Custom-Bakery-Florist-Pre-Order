using System.ComponentModel.DataAnnotations;

namespace Custom_Bakery___Florist_Pre_Order.ViewModels
{
    public class PendingRegistrationViewModel
    {
        public string Name { get; set; } = "";
        public string Email { get; set; } = "";
        public string PasswordHash { get; set; } = "";
        public string? VerificationCode { get; set; }
        public DateTime? VerificationCodeExpiry { get; set; }

        public bool Sending { get; set; } = false;
        public int SendCount { get; set; } = 0;
        public DateTime? SendTimeoutUntil { get; set; }

        public int IncorrectCodeAttempts { get; set; }

    }
}
