using System.ComponentModel.DataAnnotations;

namespace DebrecenSpotter.Shared.Dtos
{
    public class CreateSightDto
    {
        [Required(ErrorMessage = "Name is required!")]
        [Length(1, 100, ErrorMessage = "Name must be between 1 and 100 characters!")]
        public string Name { get; set; } = string.Empty;

        [Required(ErrorMessage = "Description is required!")]
        [Length(1, 1000, ErrorMessage = "Description must be between 1 and 1000 characters!")]
        public string Description { get; set; } = string.Empty;

        [Required(ErrorMessage = "Longitude is required!")]
        [Range(21.0, 23.0, ErrorMessage = "The given longitude is outside of the permitted range!")]
        public double? Longitude { get; set; }

        [Required(ErrorMessage = "Latitude is required!")]
        [Range(47.0, 48.0, ErrorMessage = "The given latitude is outside of the permitted range!")]
        public double? Latitude { get; set; }
    }
}