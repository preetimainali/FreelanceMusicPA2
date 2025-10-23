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
    public class AvailabilityController : ControllerBase
    {
        private readonly DatabaseService _dbService;

        public AvailabilityController(DatabaseService dbService)
        {
            _dbService = dbService;
        }

        [HttpGet("blocks/{teacherId}")]
        public async Task<ActionResult<List<AvailabilityBlock>>> GetAvailabilityBlocks(int teacherId)
        {
            try
            {
                using var connection = await _dbService.GetConnectionAsync();
                var command = connection.CreateCommand();
                command.CommandText = @"
                    SELECT Id, TeacherId, StartDateTime, EndDateTime, RecurrenceRule, 
                           IsRecurring, RecurrenceEndDate, IsActive, CreatedAt, UpdatedAt
                    FROM AvailabilityBlocks 
                    WHERE TeacherId = @TeacherId AND IsActive = 1
                    ORDER BY StartDateTime";
                command.Parameters.AddWithValue("@TeacherId", teacherId);

                var blocks = new List<AvailabilityBlock>();
                using var reader = await command.ExecuteReaderAsync();
                
                while (await reader.ReadAsync())
                {
                    blocks.Add(new AvailabilityBlock
                    {
                        Id = reader.GetInt32(0),
                        TeacherId = reader.GetInt32(1),
                        StartDateTime = reader.GetDateTime(2),
                        EndDateTime = reader.GetDateTime(3),
                        RecurrenceRule = reader.IsDBNull(4) ? null : reader.GetString(4),
                        IsRecurring = reader.GetBoolean(5),
                        RecurrenceEndDate = reader.IsDBNull(6) ? null : reader.GetString(6),
                        IsActive = reader.GetBoolean(7),
                        CreatedAt = reader.GetDateTime(8),
                        UpdatedAt = reader.GetDateTime(9)
                    });
                }

                return Ok(blocks);
            }
            catch (Exception ex)
            {
                return BadRequest($"Error retrieving availability blocks: {ex.Message}");
            }
        }

        [HttpPost("blocks")]
        public async Task<ActionResult<AvailabilityBlock>> CreateAvailabilityBlock([FromBody] CreateAvailabilityBlockRequest request)
        {
            try
            {
                // Get current user ID from JWT token
                var userIdClaim = User.FindFirst("user_id")?.Value;
                if (string.IsNullOrEmpty(userIdClaim) || !int.TryParse(userIdClaim, out int userId))
                {
                    return Unauthorized("Invalid user token");
                }

                // Verify teacher exists and belongs to current user
                using var connection = await _dbService.GetConnectionAsync();
                var verifyCommand = connection.CreateCommand();
                verifyCommand.CommandText = "SELECT Id FROM EnhancedTeachers WHERE Id = @TeacherId AND UserId = @UserId";
                verifyCommand.Parameters.AddWithValue("@TeacherId", request.TeacherId);
                verifyCommand.Parameters.AddWithValue("@UserId", userId);
                
                var teacherExists = await verifyCommand.ExecuteScalarAsync();
                if (teacherExists == null)
                {
                    return Forbid();
                }

                // Check for overlapping blocks
                var overlapCommand = connection.CreateCommand();
                overlapCommand.CommandText = @"
                    SELECT COUNT(*) FROM AvailabilityBlocks 
                    WHERE TeacherId = @TeacherId AND IsActive = 1 
                    AND ((StartDateTime < @EndDateTime AND EndDateTime > @StartDateTime))";
                overlapCommand.Parameters.AddWithValue("@TeacherId", request.TeacherId);
                overlapCommand.Parameters.AddWithValue("@StartDateTime", request.StartDateTime);
                overlapCommand.Parameters.AddWithValue("@EndDateTime", request.EndDateTime);
                
                var overlapCount = await overlapCommand.ExecuteScalarAsync();
                if (Convert.ToInt32(overlapCount) > 0)
                {
                    return BadRequest("This time slot overlaps with existing availability");
                }

                // Create availability block
                var command = connection.CreateCommand();
                command.CommandText = @"
                    INSERT INTO AvailabilityBlocks (
                        TeacherId, StartDateTime, EndDateTime, RecurrenceRule, 
                        IsRecurring, RecurrenceEndDate, IsActive, CreatedAt, UpdatedAt
                    )
                    VALUES (
                        @TeacherId, @StartDateTime, @EndDateTime, @RecurrenceRule,
                        @IsRecurring, @RecurrenceEndDate, @IsActive, @CreatedAt, @UpdatedAt
                    );
                    SELECT last_insert_rowid();";
                
                command.Parameters.AddWithValue("@TeacherId", request.TeacherId);
                command.Parameters.AddWithValue("@StartDateTime", request.StartDateTime);
                command.Parameters.AddWithValue("@EndDateTime", request.EndDateTime);
                command.Parameters.AddWithValue("@RecurrenceRule", request.RecurrenceRule ?? (object)DBNull.Value);
                command.Parameters.AddWithValue("@IsRecurring", request.IsRecurring);
                command.Parameters.AddWithValue("@RecurrenceEndDate", request.RecurrenceEndDate ?? (object)DBNull.Value);
                command.Parameters.AddWithValue("@IsActive", true);
                command.Parameters.AddWithValue("@CreatedAt", DateTime.UtcNow);
                command.Parameters.AddWithValue("@UpdatedAt", DateTime.UtcNow);

                var blockId = await command.ExecuteScalarAsync();

                // Generate slots for the block
                await GenerateSlotsForBlock(connection, Convert.ToInt32(blockId), request.TeacherId, 
                    request.StartDateTime, request.EndDateTime, request.SlotDurationMinutes);

                return CreatedAtAction(nameof(GetAvailabilityBlocks), new { teacherId = request.TeacherId }, 
                    new { id = blockId, message = "Availability block created successfully" });
            }
            catch (Exception ex)
            {
                return BadRequest($"Error creating availability block: {ex.Message}");
            }
        }

        [HttpGet("slots/{teacherId}")]
        public async Task<ActionResult<List<AvailabilitySlot>>> GetAvailabilitySlots(int teacherId, 
            [FromQuery] DateTime? startDate, [FromQuery] DateTime? endDate)
        {
            try
            {
                using var connection = await _dbService.GetConnectionAsync();
                var command = connection.CreateCommand();
                
                var whereClause = "WHERE TeacherId = @TeacherId";
                command.Parameters.AddWithValue("@TeacherId", teacherId);
                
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
                    SELECT Id, TeacherId, AvailabilityBlockId, StartDateTime, EndDateTime, 
                           Status, StudentId, LessonId, CreatedAt, UpdatedAt
                    FROM AvailabilitySlots 
                    {whereClause}
                    ORDER BY StartDateTime";

                var slots = new List<AvailabilitySlot>();
                using var reader = await command.ExecuteReaderAsync();
                
                while (await reader.ReadAsync())
                {
                    slots.Add(new AvailabilitySlot
                    {
                        Id = reader.GetInt32(0),
                        TeacherId = reader.GetInt32(1),
                        AvailabilityBlockId = reader.IsDBNull(2) ? null : reader.GetInt32(2),
                        StartDateTime = reader.GetDateTime(3),
                        EndDateTime = reader.GetDateTime(4),
                        Status = reader.GetString(5),
                        StudentId = reader.IsDBNull(6) ? null : reader.GetInt32(6),
                        LessonId = reader.IsDBNull(7) ? null : reader.GetInt32(7),
                        CreatedAt = reader.GetDateTime(8),
                        UpdatedAt = reader.GetDateTime(9)
                    });
                }

                return Ok(slots);
            }
            catch (Exception ex)
            {
                return BadRequest($"Error retrieving availability slots: {ex.Message}");
            }
        }

        [HttpDelete("blocks/{blockId}")]
        public async Task<ActionResult> DeleteAvailabilityBlock(int blockId)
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
                
                // Verify block belongs to current user
                var verifyCommand = connection.CreateCommand();
                verifyCommand.CommandText = @"
                    SELECT ab.TeacherId FROM AvailabilityBlocks ab
                    JOIN EnhancedTeachers et ON ab.TeacherId = et.Id
                    WHERE ab.Id = @BlockId AND et.UserId = @UserId";
                verifyCommand.Parameters.AddWithValue("@BlockId", blockId);
                verifyCommand.Parameters.AddWithValue("@UserId", userId);
                
                var teacherId = await verifyCommand.ExecuteScalarAsync();
                if (teacherId == null)
                {
                    return Forbid();
                }

                // Soft delete the block and associated slots
                var command = connection.CreateCommand();
                command.CommandText = @"
                    UPDATE AvailabilityBlocks SET IsActive = 0, UpdatedAt = @UpdatedAt WHERE Id = @BlockId;
                    UPDATE AvailabilitySlots SET Status = 'cancelled', UpdatedAt = @UpdatedAt 
                    WHERE AvailabilityBlockId = @BlockId AND Status = 'available'";
                command.Parameters.AddWithValue("@BlockId", blockId);
                command.Parameters.AddWithValue("@UpdatedAt", DateTime.UtcNow);

                await command.ExecuteNonQueryAsync();

                return NoContent();
            }
            catch (Exception ex)
            {
                return BadRequest($"Error deleting availability block: {ex.Message}");
            }
        }

        private async Task GenerateSlotsForBlock(SqliteConnection connection, int blockId, int teacherId, 
            DateTime startDateTime, DateTime endDateTime, int slotDurationMinutes)
        {
            var currentTime = startDateTime;
            
            while (currentTime.AddMinutes(slotDurationMinutes) <= endDateTime)
            {
                var slotEndTime = currentTime.AddMinutes(slotDurationMinutes);
                
                var command = connection.CreateCommand();
                command.CommandText = @"
                    INSERT INTO AvailabilitySlots (
                        TeacherId, AvailabilityBlockId, StartDateTime, EndDateTime, 
                        Status, CreatedAt, UpdatedAt
                    )
                    VALUES (
                        @TeacherId, @AvailabilityBlockId, @StartDateTime, @EndDateTime,
                        'available', @CreatedAt, @UpdatedAt
                    )";
                
                command.Parameters.AddWithValue("@TeacherId", teacherId);
                command.Parameters.AddWithValue("@AvailabilityBlockId", blockId);
                command.Parameters.AddWithValue("@StartDateTime", currentTime);
                command.Parameters.AddWithValue("@EndDateTime", slotEndTime);
                command.Parameters.AddWithValue("@CreatedAt", DateTime.UtcNow);
                command.Parameters.AddWithValue("@UpdatedAt", DateTime.UtcNow);
                
                await command.ExecuteNonQueryAsync();
                
                currentTime = slotEndTime;
            }
        }
    }

    public class CreateAvailabilityBlockRequest
    {
        public int TeacherId { get; set; }
        public DateTime StartDateTime { get; set; }
        public DateTime EndDateTime { get; set; }
        public string? RecurrenceRule { get; set; }
        public bool IsRecurring { get; set; } = false;
        public string? RecurrenceEndDate { get; set; }
        public int SlotDurationMinutes { get; set; } = 30;
    }
}
