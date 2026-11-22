using System.ComponentModel.DataAnnotations;

namespace DebrecenSpotter.Shared.Dtos
{
    public class CreateSightImageDto
    {

        [MaxLength(300, ErrorMessage = "Description cannot exceed 300 characters!")]
        public string Description {get; set;} = string.Empty;
    }
}