namespace DebrecenSpotter.Shared.Dtos
{
    public class SightResponseDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string CoverImagePath { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string? ImagePath { get; set; }
        public double Longitude { get; set; }
        public double Latitude { get; set; }
        public int LikesCount { get; set; }
        public int VisitsCount { get; set; }
        public bool IsLikedByCurrentUser { get; set; }
        public bool IsVisitedByCurrentUser { get; set; }
    }
}