namespace DebrecenSpotter.Shared.Dtos
{
    public class SightImageResponseDto
    {
        public int Id { get; set; }
        public int SightId { get; set; }
        public string ImagePath { get; set; } = string.Empty;
        public string Description {get; set;} = string.Empty;
        public DateTime TimeOfCreation { get; set; }
    }
}