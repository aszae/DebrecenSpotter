namespace DebrecenSpotter.Shared.Dtos
{
    public class UserResponseDto
    {
        public int Id { get; set; }
        public string UserName { get; set; } = string.Empty;
        public int TotalReceivedLikes { get; set; }
    }
}