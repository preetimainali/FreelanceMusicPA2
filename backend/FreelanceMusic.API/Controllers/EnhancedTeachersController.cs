using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Data.Sqlite;
using FreelanceMusic.API.Models;
using FreelanceMusic.API.Services;
using System.Security.Claims;

namespace FreelanceMusic.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class EnhancedTeachersController : ControllerBase
    {
        private readonly DatabaseService _dbService;

        public EnhancedTeachersController(DatabaseService dbService)
        {
            _dbService = dbService;
        }

        [HttpGet("{id}")]
        public async Task<ActionResult<EnhancedTeacher>> GetTeacher(int id)
        {
            try
            {
                using var connection = await _dbService.GetConnectionAsync();
                var command = connection.CreateCommand();
                command.CommandText = @"
                    SELECT et.*, u.Email, u.FirstName, u.LastName, u.Phone
                    FROM EnhancedTeachers et
                    JOIN Users u ON et.UserId = u.Id
                    WHERE et.Id = @Id AND et.IsActive = 1";
                command.Parameters.AddWithValue("@Id", id);

                using var reader = await command.ExecuteReaderAsync();
                
                if (await reader.ReadAsync())
                {
                    var teacher = new EnhancedTeacher
                    {
                        Id = reader.GetInt32(0),
                        UserId = reader.GetInt32(1),
                        DisplayName = reader.GetString(2),
                        Bio = reader.GetString(3),
                        ProfilePhotoUrl = reader.IsDBNull(4) ? null : reader.GetString(4),
                        VideoIntroUrl = reader.IsDBNull(5) ? null : reader.GetString(5),
                        Timezone = reader.GetString(6),
                        ProfileVisibility = reader.GetString(7),
                        TeachingExperienceYears = reader.GetInt32(8),
                        Qualifications = reader.IsDBNull(9) ? null : reader.GetString(9),
                        LanguagesSpoken = reader.IsDBNull(10) ? null : reader.GetString(10),
                        PrimaryLocation = reader.IsDBNull(11) ? null : reader.GetString(11),
                        CustomRatePerLesson = reader.IsDBNull(12) ? null : reader.GetDecimal(12),
                        Currency = reader.GetString(13),
                        DefaultDurationMinutes = reader.GetInt32(14),
                        CreatedAt = reader.GetDateTime(15),
                        UpdatedAt = reader.GetDateTime(16),
                        IsApproved = reader.GetBoolean(17),
                        IsActive = reader.GetBoolean(18)
                    };
                    return Ok(teacher);
                }

                return NotFound($"Teacher with ID {id} not found");
            }
            catch (Exception ex)
            {
                return BadRequest($"Error retrieving teacher: {ex.Message}");
            }
        }

        [HttpPost]
        public async Task<ActionResult<EnhancedTeacher>> CreateTeacher([FromBody] CreateTeacherRequest request)
        {
            try
            {
                // Get current user ID from JWT token
                var userIdClaim = User.FindFirst("user_id")?.Value;
                if (string.IsNullOrEmpty(userIdClaim) || !int.TryParse(userIdClaim, out int userId))
                {
                    return Unauthorized("Invalid user token");
                }

                using var connection = await _dbService.GetConnectionAsync();
                var command = connection.CreateCommand();
                command.CommandText = @"
                    INSERT INTO EnhancedTeachers (
                        UserId, DisplayName, Bio, ProfilePhotoUrl, VideoIntroUrl, Timezone, 
                        ProfileVisibility, TeachingExperienceYears, Qualifications, LanguagesSpoken, 
                        PrimaryLocation, CustomRatePerLesson, Currency, DefaultDurationMinutes, 
                        CreatedAt, UpdatedAt, IsApproved, IsActive
                    )
                    VALUES (
                        @UserId, @DisplayName, @Bio, @ProfilePhotoUrl, @VideoIntroUrl, @Timezone,
                        @ProfileVisibility, @TeachingExperienceYears, @Qualifications, @LanguagesSpoken,
                        @PrimaryLocation, @CustomRatePerLesson, @Currency, @DefaultDurationMinutes,
                        @CreatedAt, @UpdatedAt, @IsApproved, @IsActive
                    );
                    SELECT last_insert_rowid();";
                
                command.Parameters.AddWithValue("@UserId", userId);
                command.Parameters.AddWithValue("@DisplayName", request.DisplayName);
                command.Parameters.AddWithValue("@Bio", request.Bio);
                command.Parameters.AddWithValue("@ProfilePhotoUrl", request.ProfilePhotoUrl ?? (object)DBNull.Value);
                command.Parameters.AddWithValue("@VideoIntroUrl", request.VideoIntroUrl ?? (object)DBNull.Value);
                command.Parameters.AddWithValue("@Timezone", request.Timezone);
                command.Parameters.AddWithValue("@ProfileVisibility", request.ProfileVisibility);
                command.Parameters.AddWithValue("@TeachingExperienceYears", request.TeachingExperienceYears);
                command.Parameters.AddWithValue("@Qualifications", request.Qualifications ?? (object)DBNull.Value);
                command.Parameters.AddWithValue("@LanguagesSpoken", request.LanguagesSpoken ?? (object)DBNull.Value);
                command.Parameters.AddWithValue("@PrimaryLocation", request.PrimaryLocation ?? (object)DBNull.Value);
                command.Parameters.AddWithValue("@CustomRatePerLesson", request.CustomRatePerLesson ?? (object)DBNull.Value);
                command.Parameters.AddWithValue("@Currency", request.Currency);
                command.Parameters.AddWithValue("@DefaultDurationMinutes", request.DefaultDurationMinutes);
                command.Parameters.AddWithValue("@CreatedAt", DateTime.UtcNow);
                command.Parameters.AddWithValue("@UpdatedAt", DateTime.UtcNow);
                command.Parameters.AddWithValue("@IsApproved", false);
                command.Parameters.AddWithValue("@IsActive", true);

                var id = await command.ExecuteScalarAsync();
                var teacherId = Convert.ToInt32(id);

                // Add instruments
                if (request.Instruments != null && request.Instruments.Any())
                {
                    foreach (var instrument in request.Instruments)
                    {
                        var instrumentCommand = connection.CreateCommand();
                        instrumentCommand.CommandText = @"
                            INSERT INTO TeacherInstruments (TeacherId, InstrumentId, InstrumentName, IsPrimary, CreatedAt)
                            VALUES (@TeacherId, @InstrumentId, @InstrumentName, @IsPrimary, @CreatedAt)";
                        
                        instrumentCommand.Parameters.AddWithValue("@TeacherId", teacherId);
                        instrumentCommand.Parameters.AddWithValue("@InstrumentId", instrument.InstrumentId);
                        instrumentCommand.Parameters.AddWithValue("@InstrumentName", instrument.InstrumentName);
                        instrumentCommand.Parameters.AddWithValue("@IsPrimary", instrument.IsPrimary);
                        instrumentCommand.Parameters.AddWithValue("@CreatedAt", DateTime.UtcNow);
                        
                        await instrumentCommand.ExecuteNonQueryAsync();
                    }
                }

                return CreatedAtAction(nameof(GetTeacher), new { id = teacherId }, new { id = teacherId });
            }
            catch (Exception ex)
            {
                return BadRequest($"Error creating teacher profile: {ex.Message}");
            }
        }

        [HttpPut("{id}")]
        public async Task<ActionResult<EnhancedTeacher>> UpdateTeacher(int id, [FromBody] UpdateTeacherRequest request)
        {
            try
            {
                // Get current user ID from JWT token
                var userIdClaim = User.FindFirst("user_id")?.Value;
                if (string.IsNullOrEmpty(userIdClaim) || !int.TryParse(userIdClaim, out int userId))
                {
                    return Unauthorized("Invalid user token");
                }

                using var connection = await _dbService.GetConnectionAsync();
                
                // Verify teacher belongs to current user
                var verifyCommand = connection.CreateCommand();
                verifyCommand.CommandText = "SELECT UserId FROM EnhancedTeachers WHERE Id = @Id";
                verifyCommand.Parameters.AddWithValue("@Id", id);
                
                var teacherUserId = await verifyCommand.ExecuteScalarAsync();
                if (teacherUserId == null || Convert.ToInt32(teacherUserId) != userId)
                {
                    return Forbid();
                }

                var command = connection.CreateCommand();
                command.CommandText = @"
                    UPDATE EnhancedTeachers 
                    SET DisplayName = @DisplayName, Bio = @Bio, ProfilePhotoUrl = @ProfilePhotoUrl,
                        VideoIntroUrl = @VideoIntroUrl, Timezone = @Timezone, ProfileVisibility = @ProfileVisibility,
                        TeachingExperienceYears = @TeachingExperienceYears, Qualifications = @Qualifications,
                        LanguagesSpoken = @LanguagesSpoken, PrimaryLocation = @PrimaryLocation,
                        CustomRatePerLesson = @CustomRatePerLesson, Currency = @Currency,
                        DefaultDurationMinutes = @DefaultDurationMinutes, UpdatedAt = @UpdatedAt
                    WHERE Id = @Id";
                
                command.Parameters.AddWithValue("@Id", id);
                command.Parameters.AddWithValue("@DisplayName", request.DisplayName);
                command.Parameters.AddWithValue("@Bio", request.Bio);
                command.Parameters.AddWithValue("@ProfilePhotoUrl", request.ProfilePhotoUrl ?? (object)DBNull.Value);
                command.Parameters.AddWithValue("@VideoIntroUrl", request.VideoIntroUrl ?? (object)DBNull.Value);
                command.Parameters.AddWithValue("@Timezone", request.Timezone);
                command.Parameters.AddWithValue("@ProfileVisibility", request.ProfileVisibility);
                command.Parameters.AddWithValue("@TeachingExperienceYears", request.TeachingExperienceYears);
                command.Parameters.AddWithValue("@Qualifications", request.Qualifications ?? (object)DBNull.Value);
                command.Parameters.AddWithValue("@LanguagesSpoken", request.LanguagesSpoken ?? (object)DBNull.Value);
                command.Parameters.AddWithValue("@PrimaryLocation", request.PrimaryLocation ?? (object)DBNull.Value);
                command.Parameters.AddWithValue("@CustomRatePerLesson", request.CustomRatePerLesson ?? (object)DBNull.Value);
                command.Parameters.AddWithValue("@Currency", request.Currency);
                command.Parameters.AddWithValue("@DefaultDurationMinutes", request.DefaultDurationMinutes);
                command.Parameters.AddWithValue("@UpdatedAt", DateTime.UtcNow);

                var rowsAffected = await command.ExecuteNonQueryAsync();
                
                if (rowsAffected > 0)
                {
                    return Ok(new { message = "Teacher profile updated successfully" });
                }

                return NotFound($"Teacher with ID {id} not found");
            }
            catch (Exception ex)
            {
                return BadRequest($"Error updating teacher: {ex.Message}");
            }
        }
    }

    public class CreateTeacherRequest
    {
        public string DisplayName { get; set; } = string.Empty;
        public string Bio { get; set; } = string.Empty;
        public string? ProfilePhotoUrl { get; set; }
        public string? VideoIntroUrl { get; set; }
        public string Timezone { get; set; } = "UTC";
        public string ProfileVisibility { get; set; } = "public";
        public int TeachingExperienceYears { get; set; }
        public string? Qualifications { get; set; }
        public string? LanguagesSpoken { get; set; }
        public string? PrimaryLocation { get; set; }
        public decimal? CustomRatePerLesson { get; set; }
        public string Currency { get; set; } = "USD";
        public int DefaultDurationMinutes { get; set; } = 30;
        public List<TeacherInstrumentRequest>? Instruments { get; set; }
    }

    public class UpdateTeacherRequest
    {
        public string DisplayName { get; set; } = string.Empty;
        public string Bio { get; set; } = string.Empty;
        public string? ProfilePhotoUrl { get; set; }
        public string? VideoIntroUrl { get; set; }
        public string Timezone { get; set; } = "UTC";
        public string ProfileVisibility { get; set; } = "public";
        public int TeachingExperienceYears { get; set; }
        public string? Qualifications { get; set; }
        public string? LanguagesSpoken { get; set; }
        public string? PrimaryLocation { get; set; }
        public decimal? CustomRatePerLesson { get; set; }
        public string Currency { get; set; } = "USD";
        public int DefaultDurationMinutes { get; set; } = 30;
    }

    public class TeacherInstrumentRequest
    {
        public int InstrumentId { get; set; }
        public string InstrumentName { get; set; } = string.Empty;
        public bool IsPrimary { get; set; } = false;
    }
}
