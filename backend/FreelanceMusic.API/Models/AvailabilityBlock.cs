namespace FreelanceMusic.API.Models
{
    public class AvailabilityBlock
    {
        public int Id { get; set; }
        
        public int TeacherId { get; set; }
        
        public DateTime StartDateTime { get; set; }
        
        public DateTime EndDateTime { get; set; }
        
        public string? RecurrenceRule { get; set; } // RRULE format for recurring blocks
        
        public bool IsRecurring { get; set; } = false;
        
        public string? RecurrenceEndDate { get; set; }
        
        public bool IsActive { get; set; } = true;
        
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    }
}
