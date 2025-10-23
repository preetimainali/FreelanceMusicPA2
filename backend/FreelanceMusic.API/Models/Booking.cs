namespace FreelanceMusic.API.Models
{
    public class Booking
    {
        public int Id { get; set; }
        public int LessonId { get; set; }
        public int StudentId { get; set; }
        public int TeacherId { get; set; }
        public DateTime DateTime { get; set; }
    }
}
