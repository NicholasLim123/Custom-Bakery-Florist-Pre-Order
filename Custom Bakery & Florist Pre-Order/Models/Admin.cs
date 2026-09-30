using System.ComponentModel.DataAnnotations;

namespace Custom_Bakery___Florist_Pre_Order.Models
{
    public class Admin
    {
        [Key]
        public int AdminID { get; set; }
        [Required]
        [MinLength(3, ErrorMessage = "Username must be at least 3 characters long.")]
        public string AdminName { get; set; }
        [Required]
        [MinLength(3, ErrorMessage = "Admin password must be at least 3 characters long.")]
        public string Password { get; set; }
    }
}
