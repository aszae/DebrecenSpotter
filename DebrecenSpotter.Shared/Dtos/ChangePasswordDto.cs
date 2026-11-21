using System.ComponentModel.DataAnnotations;

namespace DebrecenSpotter.Shared.Dtos
{
    public class ChangePasswordDto
    {
        [Required(ErrorMessage = "Current password is required!")]
        public string CurrentPassword { get; set; } = string.Empty;

        [Required(ErrorMessage = "New password is required!")]
        [Length(6, 30, ErrorMessage = "New password must be between 6 and 30 characters long!")]
        public string NewPassword { get; set; } = string.Empty;

        [Required(ErrorMessage = "Password confirmation is required!")]
        [Compare(nameof(NewPassword), ErrorMessage = "Passwords do not match!")]
        public string ConfirmNewPassword { get; set; } = string.Empty;
    }
}