using Custom_Bakery___Florist_Pre_Order.Enums;
using Custom_Bakery___Florist_Pre_Order.Modules;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.Diagnostics.Contracts;

namespace Custom_Bakery___Florist_Pre_Order.Models
{
    [Index(nameof(CustomerName), IsUnique = true)]
    [Index(nameof(Email), IsUnique = true)]
    public class Customer
    {
        [Key]
        public int CustomerID { get; set; }

        [Required]
        public string CustomerName { get; set; }

        [Required]
        public string Email { get; set; }

        [Required]
        public string PasswordHash { get; set; }

        public UserStatus Status { get; set; } = UserStatus.Inactive;
        public DateTime? SuspensionPeriod { get; set; }
        public int LoginAttempts { get; set; }
        public string? Thumbnail { get; set; }

        public ICollection<PreOrder> PreOrders { get; set; } = new List<PreOrder>();
    }
}
