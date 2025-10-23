using System.ComponentModel.DataAnnotations;

namespace FreelanceMusic.API.Models
{
    public class EnhancedTeacher
    {
        public int Id { get; set; }
        
        [Required]
        public int UserId { get; set; }
        
        [Required]
        [StringLength(100)]
        public string DisplayName { get; set; } = string.Empty;
        
        [Required]
        [StringLength(500, MinimumLength = 50)]
        public string Bio { get; set; } = string.Empty;
        
        public string? ProfilePhotoUrl { get; set; }
        
        public string? VideoIntroUrl { get; set; }
        
        [Required]
        public string Timezone { get; set; } = "UTC";
        
        [Required]
        public string ProfileVisibility { get; set; } = "public"; // public, private
        
        [Required]
        [Range(0, 50)]
        public int TeachingExperienceYears { get; set; }
        
        public string? Qualifications { get; set; }
        
        public string? LanguagesSpoken { get; set; } // JSON array as string
        
        public string? PrimaryLocation { get; set; }
        
        public decimal? CustomRatePerLesson { get; set; }
        
        public string? Currency { get; set; } = "USD";
        
        public int DefaultDurationMinutes { get; set; } = 30;
        
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
        
        public bool IsApproved { get; set; } = false;
        
        public bool IsActive { get; set; } = true;
    }
}
