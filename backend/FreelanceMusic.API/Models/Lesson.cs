namespace FreelanceMusic.API.Models
{
    public class Lesson
    {
        public int Id { get; set; }
        public int TeacherId { get; set; }
        public int? StudentId { get; set; }
        public string Instrument { get; set; } = string.Empty;
        public DateTime DateTime { get; set; }
        public string Type { get; set; } = string.Empty; // "in-person" or "virtual"
        public string? SheetMusicPath { get; set; }
    }
}
