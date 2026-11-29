using System.ComponentModel.DataAnnotations;

namespace DebrecenSpotter.Shared.Dtos
{
    public class RegisterRequestDto
    {
        [Required(ErrorMessage = "Username is required!")]
        [Length(3, 25, ErrorMessage = "Username must be between 3 and 25 characters long!")]
        public string UserName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Email is required!")]
        [EmailAddress(ErrorMessage = "Invalid email format!")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Password is required!")]
        [Length(6, 30, ErrorMessage = "The password must be between 6 and 30 characters long!")]
        public string Password { get; set; } = string.Empty;

        [Required(ErrorMessage = "Password confirmation is required!")]
        [Compare(nameof(Password), ErrorMessage = "Passwords do not match!")]
        public string ConfirmPassword { get; set; } = string.Empty;
    }
}