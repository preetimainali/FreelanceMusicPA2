namespace FreelanceMusic.API.Models
{
    public class TeacherInstrument
    {
        public int Id { get; set; }
        
        public int TeacherId { get; set; }
        
        public int InstrumentId { get; set; }
        
        public string InstrumentName { get; set; } = string.Empty;
        
        public bool IsPrimary { get; set; } = false;
        
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
