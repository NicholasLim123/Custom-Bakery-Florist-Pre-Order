using Custom_Bakery___Florist_Pre_Order.Enums;
using System.ComponentModel.DataAnnotations;
using System.Diagnostics.Contracts;

namespace Custom_Bakery___Florist_Pre_Order.Models
{
    public class Customer
    {
        [Key]
        public int CustomerID { get; set; }
        [Required]
        [MinLength(3, ErrorMessage = "Username must be at least 3 characters long.")]
        public string CustomerName { get; set; }
        [Required]
        [RegularExpression(
            @"^[^@\s]+@[^@\s]+\.[^@\s]+$",
            ErrorMessage = "Please enter a valid email address."
        )]
        public string Email { get; set; }
        [Required]
        [RegularExpression(
            @"^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)(?=.*[^A-Za-z0-9]).{8,}$",
            ErrorMessage = "Password must be at least 8 characters and include an uppercase letter, lowercase letter, number, and special character."
        )]
        public string Password { get; set; }
        public UserStatus Status { get; set; } = UserStatus.Inactive;
        public DateTime? SuspensionPeriod { get; set; }
        public string? Thumbnail { get; set; }

        public ICollection<PreOrder> PreOrders { get; set; } = new List<PreOrder>();
    }
}
