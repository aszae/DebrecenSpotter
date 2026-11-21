using System.ComponentModel.DataAnnotations;

namespace DebrecenSpotter.Shared.Dtos
{
    public class UpdateSpottingDto
    {
        [Required(ErrorMessage = "Longitude is required!")]
        [Range(21.2, 22.0, ErrorMessage = "The given longitude is outside of the permitted range!")]
        public double? Longitude {get; set;}

        [Required(ErrorMessage = "Latitude is required!")]
        [Range(47.3, 47.8, ErrorMessage = "The given latitude is outside of the permitted range!")]
        public double? Latitude {get; set;}
        
        [Length(0,500, ErrorMessage ="The description cannot exceed the character limit!")]
        public string? Description {get; set;}
    }
}