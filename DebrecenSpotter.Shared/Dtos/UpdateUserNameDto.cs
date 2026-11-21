using System.ComponentModel.DataAnnotations;

namespace DebrecenSpotter.Shared.Dtos
{
    public class UpdateUserNameDto
    {
        [Required(ErrorMessage = "Username is required!")]
        [Length(3, 25, ErrorMessage = "Username must be between 3 and 25 characters long!")]
        public string UserName { get; set; } = string.Empty;
    }
}