namespace FreelanceMusic.API.Models
{
    public class TeacherAvailability
    {
        public int Id { get; set; }
        public int TeacherId { get; set; }
        public string Date { get; set; } = string.Empty;
        public string StartTime { get; set; } = string.Empty;
        public string EndTime { get; set; } = string.Empty;
        public int Duration { get; set; }
        public string Type { get; set; } = string.Empty;
        public bool IsAvailable { get; set; } = true;
        public int? StudentId { get; set; }
    }
}
