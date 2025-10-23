namespace FreelanceMusic.API.Models
{
    public class LessonFinancial
    {
        public int Id { get; set; }
        
        public int LessonId { get; set; }
        
        public decimal AppliedRate { get; set; }
        
        public decimal PlatformFee { get; set; }
        
        public decimal PayoutAmount { get; set; }
        
        public string Currency { get; set; } = "USD";
        
        public string PaymentStatus { get; set; } = "pending"; // pending, paid, failed, refunded
        
        public string? PaymentIntentId { get; set; }
        
        public DateTime? PaidAt { get; set; }
        
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    }
}
