// SightGalleryResponseDto.cs
namespace DebrecenSpotter.Shared.Dtos
{
    public class SightGalleryResponseDto
    {
        public int Id { get; set; }
        public int SightId { get; set; }
        public string ImagePath { get; set; } = string.Empty;
        public DateTime TimeOfCreation { get; set; }
    }
}