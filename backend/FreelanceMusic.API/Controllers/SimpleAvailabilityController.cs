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
    public class SimpleAvailabilityController : ControllerBase
    {
        private readonly DatabaseService _dbService;

        public SimpleAvailabilityController(DatabaseService dbService)
        {
            _dbService = dbService;
        }

        // GET /api/simpleavailability/available - Get all available slots for students to browse
        [HttpGet("available")]
        public async Task<ActionResult<List<object>>> GetAvailableSlots()
        {
            try
            {
                using var connection = await _dbService.GetConnectionAsync();
                var command = connection.CreateCommand();
                command.CommandText = @"
                    SELECT sa.*, u.FirstName, u.LastName, u.Email 
                    FROM SimpleAvailability sa
                    JOIN Users u ON sa.TeacherId = u.Id
                    WHERE sa.IsAvailable = 1 
                    AND sa.Date >= date('now')
                    AND (sa.Date > date('now') OR (sa.Date = date('now') AND sa.StartTime > time('now')))
                    ORDER BY sa.Date, sa.StartTime";
                
                var availabilities = new List<object>();
                using var reader = await command.ExecuteReaderAsync();
                
                while (await reader.ReadAsync())
                {
                    availabilities.Add(new
                    {
                        Id = reader.GetInt32(0),
                        TeacherId = reader.GetInt32(1),
                        Date = reader.GetString(2),
                        StartTime = reader.GetString(3),
                        EndTime = reader.GetString(4),
                        Duration = reader.GetInt32(5),
                        Type = reader.GetString(6),
                        Rate = reader.GetDecimal(8),
                        IsAvailable = reader.GetBoolean(7),
                        TeacherName = $"{reader.GetString(9)} {reader.GetString(10)}",
                        TeacherEmail = reader.GetString(11)
                    });
                }
                
                return Ok(availabilities);
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = $"Error retrieving available slots: {ex.Message}" });
            }
        }

        // GET /api/simpleavailability/{teacherId} - Get availability for a specific teacher
        [HttpGet("{teacherId}")]
        public async Task<ActionResult<List<SimpleAvailability>>> GetTeacherAvailability(int teacherId)
        {
            try
            {
                using var connection = await _dbService.GetConnectionAsync();
                var command = connection.CreateCommand();
                command.CommandText = "SELECT * FROM SimpleAvailability WHERE TeacherId = @TeacherId ORDER BY Date, StartTime";
                command.Parameters.AddWithValue("@TeacherId", teacherId);

                var availabilities = new List<SimpleAvailability>();
                using var reader = await command.ExecuteReaderAsync();
                
                while (await reader.ReadAsync())
                {
                    availabilities.Add(new SimpleAvailability
                    {
                        Id = reader.GetInt32(0),
                        TeacherId = reader.GetInt32(1),
                        Date = reader.GetString(2),
                        StartTime = reader.GetString(3),
                        EndTime = reader.GetString(4),
                        Duration = reader.GetInt32(5),
                        Type = reader.GetString(6),
                        Rate = reader.GetDecimal(8),
                        IsAvailable = reader.GetBoolean(7)
                    });
                }

                return Ok(availabilities);
            }
            catch (Exception ex)
            {
                return BadRequest($"Error retrieving teacher availability: {ex.Message}");
            }
        }

        // POST /api/simpleavailability - Create new availability slot
        [HttpPost]
        public async Task<ActionResult<SimpleAvailability>> CreateAvailability([FromBody] SimpleAvailability availability)
        {
            try
            {
                using var connection = await _dbService.GetConnectionAsync();
                var command = connection.CreateCommand();
                command.CommandText = @"
                    INSERT INTO SimpleAvailability (TeacherId, Date, StartTime, EndTime, Duration, Type, Rate, IsAvailable)
                    VALUES (@TeacherId, @Date, @StartTime, @EndTime, @Duration, @Type, @Rate, @IsAvailable);
                    SELECT last_insert_rowid();";
                
                command.Parameters.AddWithValue("@TeacherId", availability.TeacherId);
                command.Parameters.AddWithValue("@Date", availability.Date);
                command.Parameters.AddWithValue("@StartTime", availability.StartTime);
                command.Parameters.AddWithValue("@EndTime", availability.EndTime);
                command.Parameters.AddWithValue("@Duration", availability.Duration);
                command.Parameters.AddWithValue("@Type", availability.Type);
                command.Parameters.AddWithValue("@Rate", availability.Rate);
                command.Parameters.AddWithValue("@IsAvailable", availability.IsAvailable);

                var id = await command.ExecuteScalarAsync();
                availability.Id = Convert.ToInt32(id);

                return CreatedAtAction(nameof(GetTeacherAvailability), new { teacherId = availability.TeacherId }, availability);
            }
            catch (Exception ex)
            {
                return BadRequest($"Error creating availability: {ex.Message}");
            }
        }

        // DELETE /api/simpleavailability/{id} - Delete availability slot
        [HttpDelete("{id}")]
        public async Task<ActionResult> DeleteAvailability(int id)
        {
            try
            {
                using var connection = await _dbService.GetConnectionAsync();
                var command = connection.CreateCommand();
                command.CommandText = "DELETE FROM SimpleAvailability WHERE Id = @Id";
                command.Parameters.AddWithValue("@Id", id);

                var rowsAffected = await command.ExecuteNonQueryAsync();
                
                if (rowsAffected > 0)
                {
                    return NoContent();
                }

                return NotFound($"Availability slot with ID {id} not found");
            }
            catch (Exception ex)
            {
                return BadRequest($"Error deleting availability: {ex.Message}");
            }
        }
    }
}
