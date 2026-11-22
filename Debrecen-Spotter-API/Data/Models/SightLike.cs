namespace DebrecenSpotter.Api.Data.Models{
    public class SightLike
    {
        public int UserId {get; set;}
        public User User {get; set;} = null!;
        public int SightId {get; set;}
        public Sight Sight {get; set;} = null!;
        public DateTime TimeStamp {get; set;}
    }
}