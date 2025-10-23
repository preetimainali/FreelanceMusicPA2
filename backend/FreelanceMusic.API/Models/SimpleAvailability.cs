namespace FreelanceMusic.API.Models
{
    public class SimpleAvailability
    {
        public int Id { get; set; }
        public int TeacherId { get; set; }
        public string Date { get; set; } = string.Empty;
        public string StartTime { get; set; } = string.Empty;
        public string EndTime { get; set; } = string.Empty;
        public int Duration { get; set; }
        public string Type { get; set; } = string.Empty;
        public decimal Rate { get; set; } = 50.00m;
        public bool IsAvailable { get; set; } = true;
    }
}
