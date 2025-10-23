namespace FreelanceMusic.API.Models
{
    public class LessonAttachment
    {
        public int Id { get; set; }
        
        public int LessonId { get; set; }
        
        public int UploaderId { get; set; }
        
        public string FileName { get; set; } = string.Empty;
        
        public string FileUrl { get; set; } = string.Empty;
        
        public string MimeType { get; set; } = string.Empty;
        
        public long FileSize { get; set; }
        
        public string? Description { get; set; }
        
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}

