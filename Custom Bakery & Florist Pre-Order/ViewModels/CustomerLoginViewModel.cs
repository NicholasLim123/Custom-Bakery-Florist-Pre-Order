using Microsoft.AspNetCore.Mvc;
using System.ComponentModel.DataAnnotations;

namespace Custom_Bakery___Florist_Pre_Order.ViewModels
{
    public class CustomerLoginViewModel
    {
        [Required]
        public string User { get; set; } = "";
        [Required]
        public string Password { get; set; } = "";
    }
}
