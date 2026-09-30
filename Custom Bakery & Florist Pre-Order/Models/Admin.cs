using System.ComponentModel.DataAnnotations;

namespace Custom_Bakery___Florist_Pre_Order.Models
{
    public class Admin
    {
        [Key]
        public int AdminID { get; set; }
        [Required]
        public string AdminName { get; set; }
        [Required]
        public string Password { get; set; }
    }
}
