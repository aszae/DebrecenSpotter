namespace DebrecenSpotter.Api.Data.Models{
    public class SightImage
    {
        public int Id {get; set;}
        public int SightId {get; set;}
        public Sight Sight {get; set;} = null!;
        public int UserId {get; set;}
        public User User {get; set;} = null!;
        public string ImagePath {get; set;} = string.Empty;
        public string Description {get; set;} = string.Empty;
        public DateTime TimeOfCreation {get; set;}
    }
}