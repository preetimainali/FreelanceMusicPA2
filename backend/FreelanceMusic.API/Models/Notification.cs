namespace FreelanceMusic.API.Models
{
    public class Notification
    {
        public int Id { get; set; }
        
        public int UserId { get; set; }
        
        public string Type { get; set; } = string.Empty; // booking_confirmation, lesson_reminder, cancellation, message, payout
        
        public string Title { get; set; } = string.Empty;
        
        public string Message { get; set; } = string.Empty;
        
        public string Channel { get; set; } = string.Empty; // email, in_app, sms
        
        public bool IsRead { get; set; } = false;
        
        public bool IsSent { get; set; } = false;
        
        public DateTime? SentAt { get; set; }
        
        public int RetryCount { get; set; } = 0;
        
        public string? ErrorMessage { get; set; }
        
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        
        public DateTime? ScheduledFor { get; set; }
    }
}

