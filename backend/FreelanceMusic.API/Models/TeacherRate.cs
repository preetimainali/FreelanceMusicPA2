namespace FreelanceMusic.API.Models
{
    public class TeacherRate
    {
        public int Id { get; set; }
        
        public int TeacherId { get; set; }
        
        public decimal Rate { get; set; }
        
        public string Currency { get; set; } = "USD";
        
        public DateTime EffectiveFrom { get; set; }
        
        public DateTime? EffectiveTo { get; set; }
        
        public bool IsActive { get; set; } = true;
        
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
