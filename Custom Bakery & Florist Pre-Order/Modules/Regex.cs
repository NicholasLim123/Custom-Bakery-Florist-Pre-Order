using System.ComponentModel.DataAnnotations;

namespace Custom_Bakery___Florist_Pre_Order.Modules
{
    public static class RegexPatterns
    {
        public const string Email = @"^[^@\s]+@[^@\s]+\.[^@\s]+$";
        public const string Password = @"^(?!.*\s)(?=.*[a-z])(?=.*[A-Z])(?=.*\d)(?=.*[^A-Za-z0-9]).{8,}$";
    }

    public static class RegexErrorMessages
    {
        public const string Email = "Please enter a valid email address.";
        public const string Password = "Password must be at least 8 characters, contain no spaces, and include an uppercase letter, lowercase letter, number, and special character.";
    }
}
