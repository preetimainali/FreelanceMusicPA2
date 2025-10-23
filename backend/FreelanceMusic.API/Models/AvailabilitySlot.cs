namespace FreelanceMusic.API.Models
{
    public class AvailabilitySlot
    {
        public int Id { get; set; }
        
        public int TeacherId { get; set; }
        
        public int? AvailabilityBlockId { get; set; }
        
        public DateTime StartDateTime { get; set; }
        
        public DateTime EndDateTime { get; set; }
        
        public string Status { get; set; } = "available"; // available, booked, blocked, cancelled
        
        public int? StudentId { get; set; }
        
        public int? LessonId { get; set; }
        
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    }
}
