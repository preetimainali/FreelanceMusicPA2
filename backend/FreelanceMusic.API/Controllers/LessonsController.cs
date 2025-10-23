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
    public class LessonsController : ControllerBase
    {
        private readonly DatabaseService _dbService;

        public LessonsController(DatabaseService dbService)
        {
            _dbService = dbService;
        }

        [HttpGet("teacher/{teacherId}")]
        public async Task<ActionResult<List<EnhancedLesson>>> GetTeacherLessons(int teacherId, 
            [FromQuery] string? status, [FromQuery] DateTime? startDate, [FromQuery] DateTime? endDate)
        {
            try
            {
                // Get current user ID from JWT token
                var userIdClaim = User.FindFirst("user_id")?.Value;
                if (string.IsNullOrEmpty(userIdClaim) || !int.TryParse(userIdClaim, out int userId))
                {
                    return Unauthorized("Invalid user token");
                }

                // Verify teacher belongs to current user
                using var connection = await _dbService.GetConnectionAsync();
                var verifyCommand = connection.CreateCommand();
                verifyCommand.CommandText = "SELECT Id FROM EnhancedTeachers WHERE Id = @TeacherId AND UserId = @UserId";
                verifyCommand.Parameters.AddWithValue("@TeacherId", teacherId);
                verifyCommand.Parameters.AddWithValue("@UserId", userId);
                
                var teacherExists = await verifyCommand.ExecuteScalarAsync();
                if (teacherExists == null)
                {
                    return Forbid();
                }

                var command = connection.CreateCommand();
                var whereClause = "WHERE TeacherId = @TeacherId";
                command.Parameters.AddWithValue("@TeacherId", teacherId);
                
                if (!string.IsNullOrEmpty(status))
                {
                    whereClause += " AND Status = @Status";
                    command.Parameters.AddWithValue("@Status", status);
                }
                
                if (startDate.HasValue)
                {
                    whereClause += " AND StartDateTime >= @StartDate";
                    command.Parameters.AddWithValue("@StartDate", startDate.Value);
                }
                
                if (endDate.HasValue)
                {
                    whereClause += " AND EndDateTime <= @EndDate";
                    command.Parameters.AddWithValue("@EndDate", endDate.Value);
                }
                
                command.CommandText = $@"
                    SELECT Id, SlotId, TeacherId, StudentId, InstrumentId, InstrumentName,
                           StartDateTime, EndDateTime, DurationMinutes, Status, AppliedRate,
                           Currency, LessonType, MeetingLink, TeacherNotes, StudentNotes,
                           TeacherRating, StudentRating, ConfirmedAt, CompletedAt, CancelledAt,
                           CancellationReason, CreatedAt, UpdatedAt
                    FROM EnhancedLessons 
                    {whereClause}
                    ORDER BY StartDateTime DESC";

                var lessons = new List<EnhancedLesson>();
                using var reader = await command.ExecuteReaderAsync();
                
                while (await reader.ReadAsync())
                {
                    lessons.Add(new EnhancedLesson
                    {
                        Id = reader.GetInt32(0),
                        SlotId = reader.GetInt32(1),
                        TeacherId = reader.GetInt32(2),
                        StudentId = reader.GetInt32(3),
                        InstrumentId = reader.GetInt32(4),
                        InstrumentName = reader.GetString(5),
                        StartDateTime = reader.GetDateTime(6),
                        EndDateTime = reader.GetDateTime(7),
                        DurationMinutes = reader.GetInt32(8),
                        Status = reader.GetString(9),
                        AppliedRate = reader.GetDecimal(10),
                        Currency = reader.GetString(11),
                        LessonType = reader.GetString(12),
                        MeetingLink = reader.IsDBNull(13) ? null : reader.GetString(13),
                        TeacherNotes = reader.IsDBNull(14) ? null : reader.GetString(14),
                        StudentNotes = reader.IsDBNull(15) ? null : reader.GetString(15),
                        TeacherRating = reader.IsDBNull(16) ? null : reader.GetInt32(16),
                        StudentRating = reader.IsDBNull(17) ? null : reader.GetInt32(17),
                        ConfirmedAt = reader.IsDBNull(18) ? null : reader.GetDateTime(18),
                        CompletedAt = reader.IsDBNull(19) ? null : reader.GetDateTime(19),
                        CancelledAt = reader.IsDBNull(20) ? null : reader.GetDateTime(20),
                        CancellationReason = reader.IsDBNull(21) ? null : reader.GetString(21),
                        CreatedAt = reader.GetDateTime(22),
                        UpdatedAt = reader.GetDateTime(23)
                    });
                }

                return Ok(lessons);
            }
            catch (Exception ex)
            {
                return BadRequest($"Error retrieving lessons: {ex.Message}");
            }
        }

        [HttpPatch("{lessonId}/status")]
        public async Task<ActionResult> UpdateLessonStatus(int lessonId, [FromBody] UpdateLessonStatusRequest request)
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
                
                // Verify lesson belongs to current user
                var verifyCommand = connection.CreateCommand();
                verifyCommand.CommandText = @"
                    SELECT el.TeacherId FROM EnhancedLessons el
                    JOIN EnhancedTeachers et ON el.TeacherId = et.Id
                    WHERE el.Id = @LessonId AND et.UserId = @UserId";
                verifyCommand.Parameters.AddWithValue("@LessonId", lessonId);
                verifyCommand.Parameters.AddWithValue("@UserId", userId);
                
                var teacherId = await verifyCommand.ExecuteScalarAsync();
                if (teacherId == null)
                {
                    return Forbid();
                }

                // Update lesson status
                var command = connection.CreateCommand();
                command.CommandText = @"
                    UPDATE EnhancedLessons 
                    SET Status = @Status, UpdatedAt = @UpdatedAt";
                
                command.Parameters.AddWithValue("@LessonId", lessonId);
                command.Parameters.AddWithValue("@Status", request.Status);
                command.Parameters.AddWithValue("@UpdatedAt", DateTime.UtcNow);
                
                // Add status-specific fields
                switch (request.Status.ToLower())
                {
                    case "confirmed":
                        command.CommandText += ", ConfirmedAt = @ConfirmedAt";
                        command.Parameters.AddWithValue("@ConfirmedAt", DateTime.UtcNow);
                        break;
                    case "completed":
                        command.CommandText += ", CompletedAt = @CompletedAt";
                        command.Parameters.AddWithValue("@CompletedAt", DateTime.UtcNow);
                        break;
                    case "cancelled":
                        command.CommandText += ", CancelledAt = @CancelledAt, CancellationReason = @CancellationReason";
                        command.Parameters.AddWithValue("@CancelledAt", DateTime.UtcNow);
                        command.Parameters.AddWithValue("@CancellationReason", request.CancellationReason ?? (object)DBNull.Value);
                        break;
                }
                
                command.CommandText += " WHERE Id = @LessonId";

                var rowsAffected = await command.ExecuteNonQueryAsync();
                
                if (rowsAffected > 0)
                {
                    // Update corresponding slot status
                    var slotCommand = connection.CreateCommand();
                    slotCommand.CommandText = @"
                        UPDATE AvailabilitySlots 
                        SET Status = @SlotStatus, UpdatedAt = @UpdatedAt 
                        WHERE Id = (SELECT SlotId FROM EnhancedLessons WHERE Id = @LessonId)";
                    slotCommand.Parameters.AddWithValue("@SlotStatus", request.Status == "cancelled" ? "available" : "booked");
                    slotCommand.Parameters.AddWithValue("@UpdatedAt", DateTime.UtcNow);
                    slotCommand.Parameters.AddWithValue("@LessonId", lessonId);
                    await slotCommand.ExecuteNonQueryAsync();

                    return Ok(new { message = "Lesson status updated successfully" });
                }

                return NotFound($"Lesson with ID {lessonId} not found");
            }
            catch (Exception ex)
            {
                return BadRequest($"Error updating lesson status: {ex.Message}");
            }
        }

        [HttpPost("{lessonId}/attachments")]
        public async Task<ActionResult<LessonAttachment>> AddLessonAttachment(int lessonId, [FromBody] AddAttachmentRequest request)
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
                
                // Verify lesson belongs to current user
                var verifyCommand = connection.CreateCommand();
                verifyCommand.CommandText = @"
                    SELECT el.TeacherId FROM EnhancedLessons el
                    JOIN EnhancedTeachers et ON el.TeacherId = et.Id
                    WHERE el.Id = @LessonId AND et.UserId = @UserId";
                verifyCommand.Parameters.AddWithValue("@LessonId", lessonId);
                verifyCommand.Parameters.AddWithValue("@UserId", userId);
                
                var teacherId = await verifyCommand.ExecuteScalarAsync();
                if (teacherId == null)
                {
                    return Forbid();
                }

                var command = connection.CreateCommand();
                command.CommandText = @"
                    INSERT INTO LessonAttachments (
                        LessonId, UploaderId, FileName, FileUrl, MimeType, 
                        FileSize, Description, CreatedAt
                    )
                    VALUES (
                        @LessonId, @UploaderId, @FileName, @FileUrl, @MimeType,
                        @FileSize, @Description, @CreatedAt
                    );
                    SELECT last_insert_rowid();";
                
                command.Parameters.AddWithValue("@LessonId", lessonId);
                command.Parameters.AddWithValue("@UploaderId", userId);
                command.Parameters.AddWithValue("@FileName", request.FileName);
                command.Parameters.AddWithValue("@FileUrl", request.FileUrl);
                command.Parameters.AddWithValue("@MimeType", request.MimeType);
                command.Parameters.AddWithValue("@FileSize", request.FileSize);
                command.Parameters.AddWithValue("@Description", request.Description ?? (object)DBNull.Value);
                command.Parameters.AddWithValue("@CreatedAt", DateTime.UtcNow);

                var attachmentId = await command.ExecuteScalarAsync();

                return CreatedAtAction(nameof(GetTeacherLessons), new { teacherId = teacherId }, 
                    new { id = attachmentId, message = "Attachment added successfully" });
            }
            catch (Exception ex)
            {
                return BadRequest($"Error adding attachment: {ex.Message}");
            }
        }

        [HttpGet("{lessonId}/attachments")]
        public async Task<ActionResult<List<LessonAttachment>>> GetLessonAttachments(int lessonId)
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
                
                // Verify lesson belongs to current user
                var verifyCommand = connection.CreateCommand();
                verifyCommand.CommandText = @"
                    SELECT el.TeacherId FROM EnhancedLessons el
                    JOIN EnhancedTeachers et ON el.TeacherId = et.Id
                    WHERE el.Id = @LessonId AND et.UserId = @UserId";
                verifyCommand.Parameters.AddWithValue("@LessonId", lessonId);
                verifyCommand.Parameters.AddWithValue("@UserId", userId);
                
                var teacherId = await verifyCommand.ExecuteScalarAsync();
                if (teacherId == null)
                {
                    return Forbid();
                }

                var command = connection.CreateCommand();
                command.CommandText = @"
                    SELECT Id, LessonId, UploaderId, FileName, FileUrl, MimeType, 
                           FileSize, Description, CreatedAt
                    FROM LessonAttachments 
                    WHERE LessonId = @LessonId
                    ORDER BY CreatedAt DESC";
                command.Parameters.AddWithValue("@LessonId", lessonId);

                var attachments = new List<LessonAttachment>();
                using var reader = await command.ExecuteReaderAsync();
                
                while (await reader.ReadAsync())
                {
                    attachments.Add(new LessonAttachment
                    {
                        Id = reader.GetInt32(0),
                        LessonId = reader.GetInt32(1),
                        UploaderId = reader.GetInt32(2),
                        FileName = reader.GetString(3),
                        FileUrl = reader.GetString(4),
                        MimeType = reader.GetString(5),
                        FileSize = reader.GetInt64(6),
                        Description = reader.IsDBNull(7) ? null : reader.GetString(7),
                        CreatedAt = reader.GetDateTime(8)
                    });
                }

                return Ok(attachments);
            }
            catch (Exception ex)
            {
                return BadRequest($"Error retrieving attachments: {ex.Message}");
            }
        }

        [HttpGet("admin")]
        public async Task<ActionResult<List<AdminLessonView>>> GetAdminLessons()
        {
            try
            {
                // Get current user ID from JWT token
                var userIdClaim = User.FindFirst("user_id")?.Value;
                if (string.IsNullOrEmpty(userIdClaim) || !int.TryParse(userIdClaim, out int userId))
                {
                    return Unauthorized("Invalid user token");
                }

                // Verify user is admin
                using var connection = await _dbService.GetConnectionAsync();
                var verifyCommand = connection.CreateCommand();
                verifyCommand.CommandText = "SELECT Role FROM Users WHERE Id = @UserId";
                verifyCommand.Parameters.AddWithValue("@UserId", userId);
                
                var userRole = await verifyCommand.ExecuteScalarAsync() as string;
                if (userRole?.ToLower() != "admin")
                {
                    return Forbid("Admin access required");
                }

                var command = connection.CreateCommand();
                command.CommandText = @"
                    SELECT 
                        el.Id,
                        el.StartDateTime,
                        el.EndDateTime,
                        el.DurationMinutes,
                        el.Status,
                        el.AppliedRate,
                        el.Currency,
                        el.LessonType,
                        el.TeacherNotes,
                        el.StudentNotes,
                        el.TeacherRating,
                        el.StudentRating,
                        el.ConfirmedAt,
                        el.CompletedAt,
                        el.CancelledAt,
                        el.CancellationReason,
                        el.CreatedAt,
                        el.UpdatedAt,
                        -- Teacher Information
                        et.Id as TeacherId,
                        tu.Name as TeacherName,
                        tu.Email as TeacherEmail,
                        et.Specialization as TeacherSpecialization,
                        -- Student Information
                        es.Id as StudentId,
                        su.Name as StudentName,
                        su.Email as StudentEmail,
                        es.ExperienceLevel as StudentLevel,
                        -- Instrument Information
                        ei.Id as InstrumentId,
                        ei.Name as InstrumentName,
                        ei.Category as InstrumentCategory
                    FROM EnhancedLessons el
                    LEFT JOIN EnhancedTeachers et ON el.TeacherId = et.Id
                    LEFT JOIN Users tu ON et.UserId = tu.Id
                    LEFT JOIN EnhancedStudents es ON el.StudentId = es.Id
                    LEFT JOIN Users su ON es.UserId = su.Id
                    LEFT JOIN EnhancedInstruments ei ON el.InstrumentId = ei.Id
                    ORDER BY el.StartDateTime DESC";

                var lessons = new List<AdminLessonView>();
                using var reader = await command.ExecuteReaderAsync();
                
                while (await reader.ReadAsync())
                {
                    lessons.Add(new AdminLessonView
                    {
                        Id = reader.GetInt32(0),
                        StartDateTime = reader.GetDateTime(1),
                        EndDateTime = reader.GetDateTime(2),
                        DurationMinutes = reader.GetInt32(3),
                        Status = reader.GetString(4),
                        AppliedRate = reader.GetDecimal(5),
                        Currency = reader.GetString(6),
                        LessonType = reader.GetString(7),
                        TeacherNotes = reader.IsDBNull(8) ? null : reader.GetString(8),
                        StudentNotes = reader.IsDBNull(9) ? null : reader.GetString(9),
                        TeacherRating = reader.IsDBNull(10) ? null : reader.GetInt32(10),
                        StudentRating = reader.IsDBNull(11) ? null : reader.GetInt32(11),
                        ConfirmedAt = reader.IsDBNull(12) ? null : reader.GetDateTime(12),
                        CompletedAt = reader.IsDBNull(13) ? null : reader.GetDateTime(13),
                        CancelledAt = reader.IsDBNull(14) ? null : reader.GetDateTime(14),
                        CancellationReason = reader.IsDBNull(15) ? null : reader.GetString(15),
                        CreatedAt = reader.GetDateTime(16),
                        UpdatedAt = reader.GetDateTime(17),
                        
                        // Teacher Information
                        TeacherId = reader.GetInt32(18),
                        TeacherName = reader.GetString(19),
                        TeacherEmail = reader.GetString(20),
                        TeacherSpecialization = reader.IsDBNull(21) ? null : reader.GetString(21),
                        
                        // Student Information
                        StudentId = reader.IsDBNull(22) ? null : reader.GetInt32(22),
                        StudentName = reader.IsDBNull(23) ? null : reader.GetString(23),
                        StudentEmail = reader.IsDBNull(24) ? null : reader.GetString(24),
                        StudentLevel = reader.IsDBNull(25) ? null : reader.GetString(25),
                        
                        // Instrument Information
                        InstrumentId = reader.GetInt32(26),
                        InstrumentName = reader.GetString(27),
                        InstrumentCategory = reader.IsDBNull(28) ? null : reader.GetString(28)
                    });
                }

                return Ok(lessons);
            }
            catch (Exception ex)
            {
                return BadRequest($"Error retrieving admin lessons: {ex.Message}");
            }
        }
    }

    public class UpdateLessonStatusRequest
    {
        public string Status { get; set; } = string.Empty;
        public string? CancellationReason { get; set; }
        public string? TeacherNotes { get; set; }
        public int? TeacherRating { get; set; }
    }

    public class AddAttachmentRequest
    {
        public string FileName { get; set; } = string.Empty;
        public string FileUrl { get; set; } = string.Empty;
        public string MimeType { get; set; } = string.Empty;
        public long FileSize { get; set; }
        public string? Description { get; set; }
    }

    public class AdminLessonView
    {
        public int Id { get; set; }
        public DateTime StartDateTime { get; set; }
        public DateTime EndDateTime { get; set; }
        public int DurationMinutes { get; set; }
        public string Status { get; set; } = string.Empty;
        public decimal AppliedRate { get; set; }
        public string Currency { get; set; } = string.Empty;
        public string LessonType { get; set; } = string.Empty;
        public string? TeacherNotes { get; set; }
        public string? StudentNotes { get; set; }
        public int? TeacherRating { get; set; }
        public int? StudentRating { get; set; }
        public DateTime? ConfirmedAt { get; set; }
        public DateTime? CompletedAt { get; set; }
        public DateTime? CancelledAt { get; set; }
        public string? CancellationReason { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
        
        // Teacher Information
        public int TeacherId { get; set; }
        public string TeacherName { get; set; } = string.Empty;
        public string TeacherEmail { get; set; } = string.Empty;
        public string? TeacherSpecialization { get; set; }
        
        // Student Information
        public int? StudentId { get; set; }
        public string? StudentName { get; set; }
        public string? StudentEmail { get; set; }
        public string? StudentLevel { get; set; }
        
        // Instrument Information
        public int InstrumentId { get; set; }
        public string InstrumentName { get; set; } = string.Empty;
        public string? InstrumentCategory { get; set; }
    }
}