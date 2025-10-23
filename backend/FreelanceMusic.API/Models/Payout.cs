namespace FreelanceMusic.API.Models
{
    public class Payout
    {
        public int Id { get; set; }
        
        public int TeacherId { get; set; }
        
        public decimal Amount { get; set; }
        
        public string Currency { get; set; } = "USD";
        
        public string Status { get; set; } = "pending"; // pending, processing, completed, failed
        
        public DateTime RequestedAt { get; set; } = DateTime.UtcNow;
        
        public DateTime? ProcessedAt { get; set; }
        
        public string? BankAccountId { get; set; }
        
        public string? TransactionId { get; set; }
        
        public string? FailureReason { get; set; }
        
        public decimal PlatformFee { get; set; }
        
        public decimal NetAmount { get; set; }
    }
}

