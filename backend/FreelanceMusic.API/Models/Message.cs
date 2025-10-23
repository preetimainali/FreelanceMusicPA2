namespace FreelanceMusic.API.Models
{
    public class Message
    {
        public int Id { get; set; }
        
        public int ThreadId { get; set; }
        
        public int SenderId { get; set; }
        
        public int RecipientId { get; set; }
        
        public string Body { get; set; } = string.Empty;
        
        public string? AttachmentUrl { get; set; }
        
        public string? AttachmentMimeType { get; set; }
        
        public long? AttachmentSize { get; set; }
        
        public bool IsRead { get; set; } = false;
        
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}

