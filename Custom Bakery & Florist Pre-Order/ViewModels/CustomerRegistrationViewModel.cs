using Custom_Bakery___Florist_Pre_Order.Modules;
using System.ComponentModel.DataAnnotations;

namespace Custom_Bakery___Florist_Pre_Order.ViewModels
{
    public class CustomerRegistrationViewModel
    {
        [Required]
        [MaxLength(100, ErrorMessage = "Username cannot exceed 100 characters.")]
        [MinLength(3, ErrorMessage = "Username must be at least 3 characters long.")]
        public string CustomerName { get => _customerName; set => _customerName = value?.Trim() ?? ""; }
        private string _customerName = "";

        [Required]
        [RegularExpression(RegexPatterns.Email, ErrorMessage = RegexErrorMessages.Email)]
        public string Email { get => _email; set => _email = value?.Trim() ?? ""; }
        private string _email = "";

        [Required]
        [RegularExpression(RegexPatterns.Password, ErrorMessage = RegexErrorMessages.Password)]
        public string Password { get; set; }
        [Required, Compare(nameof(Password), ErrorMessage = "Passwords do not match.")]
        public string ConfirmPassword { get; set; } = "";
    }
}
