namespace FreelanceMusic.API.Models
{
    public class EnhancedLesson
    {
        public int Id { get; set; }
        
        public int SlotId { get; set; }
        
        public int TeacherId { get; set; }
        
        public int StudentId { get; set; }
        
        public int InstrumentId { get; set; }
        
        public string InstrumentName { get; set; } = string.Empty;
        
        public DateTime StartDateTime { get; set; }
        
        public DateTime EndDateTime { get; set; }
        
        public int DurationMinutes { get; set; }
        
        public string Status { get; set; } = "pending"; // pending, confirmed, cancelled, completed, no_show, refunded
        
        public decimal AppliedRate { get; set; }
        
        public string Currency { get; set; } = "USD";
        
        public string LessonType { get; set; } = "in-person"; // in-person, virtual
        
        public string? MeetingLink { get; set; }
        
        public string? TeacherNotes { get; set; }
        
        public string? StudentNotes { get; set; }
        
        public int? TeacherRating { get; set; } // 1-5 stars
        
        public int? StudentRating { get; set; } // 1-5 stars
        
        public DateTime? ConfirmedAt { get; set; }
        
        public DateTime? CompletedAt { get; set; }
        
        public DateTime? CancelledAt { get; set; }
        
        public string? CancellationReason { get; set; }
        
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    }
}
