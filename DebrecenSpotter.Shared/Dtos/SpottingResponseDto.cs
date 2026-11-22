namespace DebrecenSpotter.Shared.Dtos
{
    public class SpottingResponseDto
    {
        public int Id { get; set; }
        public string? Description { get; set; }
        public string ImagePath { get; set; } = string.Empty;
        public double Longitude { get; set; }
        public double Latitude { get; set; }
        public DateTime TimeOfCreation { get; set; }
        public int UserId { get; set; }
        public string UserName { get; set; } = string.Empty;
        public int LikesCount { get; set; }
        public bool IsLikedByCurrentUser { get; set; }
    }
}