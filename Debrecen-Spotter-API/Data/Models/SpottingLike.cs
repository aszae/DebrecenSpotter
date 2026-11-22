namespace DebrecenSpotter.Api.Data.Models{
    public class SpottingLike
    {
        public int UserId {get; set;}
        public User User {get; set;} = null!;
        public int SpottingId {get; set;}
        public Spotting Spotting {get; set;} = null!;
        public DateTime TimeStamp {get; set;}
    }
}