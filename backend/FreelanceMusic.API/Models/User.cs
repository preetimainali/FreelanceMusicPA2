using System.ComponentModel.DataAnnotations;

namespace FreelanceMusic.API.Models
{
    public class User
    {
        public int Id { get; set; }
        
        [Required]
        [EmailAddress]
        public string Email { get; set; } = string.Empty;
        
        [Required]
        public string PasswordHash { get; set; } = string.Empty;
        
        [Required]
        public string FirstName { get; set; } = string.Empty;
        
        [Required]
        public string LastName { get; set; } = string.Empty;
        
        public string? Phone { get; set; }
        
        [Required]
        public string Role { get; set; } = string.Empty; // teacher, student, admin
        
        public bool IsEmailConfirmed { get; set; } = false;
        
        public string? EmailConfirmationToken { get; set; }
        
        public DateTime? EmailConfirmationTokenExpiry { get; set; }
        
        public string? PasswordResetToken { get; set; }
        
        public DateTime? PasswordResetTokenExpiry { get; set; }
        
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        
        public DateTime? LastLoginAt { get; set; }
        
        public bool IsActive { get; set; } = true;
    }
}
