using Custom_Bakery___Florist_Pre_Order.Modules;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;

namespace Custom_Bakery___Florist_Pre_Order.Models
{
    [Index(nameof(AdminName), IsUnique = true)]
    public class Admin
    {
        [Key]
        public int AdminID { get; set; }

        [Required]
        [MaxLength(100, ErrorMessage = "Username cannot exceed 100 characters.")]
        [MinLength(3, ErrorMessage = "Username must be at least 3 characters long.")]
        public string AdminName { get => _adminName; set => _adminName = value?.Trim() ?? ""; }
        private string _adminName = "";

        [Required]
        [RegularExpression(RegexPatterns.Password, ErrorMessage = RegexErrorMessages.Password)]
        public string Password { get; set; }
        public string? PasswordHash { get; set; }
    }
}
