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
    public class TeacherDashboardController : ControllerBase
    {
        private readonly DatabaseService _dbService;

        public TeacherDashboardController(DatabaseService dbService)
        {
            _dbService = dbService;
        }

        [HttpGet("{teacherId}")]
        public async Task<ActionResult<TeacherDashboardData>> GetDashboardData(int teacherId)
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
                verifyCommand.CommandText = "SELECT Id FROM EnhancedTeachers WHERE Id = @TeacherId AND UserId = @UserId";
                verifyCommand.Parameters.AddWithValue("@TeacherId", teacherId);
                verifyCommand.Parameters.AddWithValue("@UserId", userId);
                
                var teacherExists = await verifyCommand.ExecuteScalarAsync();
                if (teacherExists == null)
                {
                    return Forbid();
                }

                var dashboard = new TeacherDashboardData();

                // Get upcoming lessons (next 7 days)
                var upcomingCommand = connection.CreateCommand();
                upcomingCommand.CommandText = @"
                    SELECT Id, StudentId, InstrumentName, StartDateTime, EndDateTime, 
                           DurationMinutes, Status, AppliedRate, LessonType
                    FROM EnhancedLessons 
                    WHERE TeacherId = @TeacherId 
                      AND StartDateTime >= @StartDate 
                      AND StartDateTime <= @EndDate
                    ORDER BY StartDateTime ASC";
                upcomingCommand.Parameters.AddWithValue("@TeacherId", teacherId);
                upcomingCommand.Parameters.AddWithValue("@StartDate", DateTime.UtcNow);
                upcomingCommand.Parameters.AddWithValue("@EndDate", DateTime.UtcNow.AddDays(7));

                dashboard.UpcomingLessons = new List<DashboardLesson>();
                using var upcomingReader = await upcomingCommand.ExecuteReaderAsync();
                while (await upcomingReader.ReadAsync())
                {
                    dashboard.UpcomingLessons.Add(new DashboardLesson
                    {
                        Id = upcomingReader.GetInt32(0),
                        StudentId = upcomingReader.GetInt32(1),
                        InstrumentName = upcomingReader.GetString(2),
                        StartDateTime = upcomingReader.GetDateTime(3),
                        EndDateTime = upcomingReader.GetDateTime(4),
                        DurationMinutes = upcomingReader.GetInt32(5),
                        Status = upcomingReader.GetString(6),
                        AppliedRate = upcomingReader.GetDecimal(7),
                        LessonType = upcomingReader.GetString(8)
                    });
                }
                await upcomingReader.CloseAsync();

                // Get earnings summary
                var earningsCommand = connection.CreateCommand();
                earningsCommand.CommandText = @"
                    SELECT 
                        COUNT(*) as TotalLessons,
                        COALESCE(SUM(AppliedRate), 0) as TotalEarnings,
                        COALESCE(AVG(AppliedRate), 0) as AverageRate
                    FROM EnhancedLessons 
                    WHERE TeacherId = @TeacherId AND Status = 'completed'";
                earningsCommand.Parameters.AddWithValue("@TeacherId", teacherId);

                using var earningsReader = await earningsCommand.ExecuteReaderAsync();
                if (await earningsReader.ReadAsync())
                {
                    dashboard.TotalLessons = earningsReader.GetInt32(0);
                    dashboard.TotalEarnings = earningsReader.GetDecimal(1);
                    dashboard.AverageRate = earningsReader.GetDecimal(2);
                }
                await earningsReader.CloseAsync();

                // Get monthly earnings
                var monthlyCommand = connection.CreateCommand();
                monthlyCommand.CommandText = @"
                    SELECT 
                        strftime('%Y-%m', StartDateTime) as Month,
                        COUNT(*) as LessonsCount,
                        SUM(AppliedRate) as Earnings
                    FROM EnhancedLessons 
                    WHERE TeacherId = @TeacherId 
                      AND Status = 'completed'
                      AND StartDateTime >= @StartDate
                    GROUP BY strftime('%Y-%m', StartDateTime)
                    ORDER BY Month DESC
                    LIMIT 12";
                monthlyCommand.Parameters.AddWithValue("@TeacherId", teacherId);
                monthlyCommand.Parameters.AddWithValue("@StartDate", DateTime.UtcNow.AddMonths(-12));

                dashboard.MonthlyEarnings = new List<MonthlyEarnings>();
                using var monthlyReader = await monthlyCommand.ExecuteReaderAsync();
                while (await monthlyReader.ReadAsync())
                {
                    dashboard.MonthlyEarnings.Add(new MonthlyEarnings
                    {
                        Month = monthlyReader.GetString(0),
                        LessonsCount = monthlyReader.GetInt32(1),
                        Earnings = monthlyReader.GetDecimal(2)
                    });
                }
                await monthlyReader.CloseAsync();

                // Get availability summary
                var availabilityCommand = connection.CreateCommand();
                availabilityCommand.CommandText = @"
                    SELECT 
                        COUNT(*) as TotalSlots,
                        SUM(CASE WHEN Status = 'booked' THEN 1 ELSE 0 END) as BookedSlots
                    FROM AvailabilitySlots 
                    WHERE TeacherId = @TeacherId 
                      AND StartDateTime >= @StartDate";
                availabilityCommand.Parameters.AddWithValue("@TeacherId", teacherId);
                availabilityCommand.Parameters.AddWithValue("@StartDate", DateTime.UtcNow);

                using var availabilityReader = await availabilityCommand.ExecuteReaderAsync();
                if (await availabilityReader.ReadAsync())
                {
                    var totalSlots = availabilityReader.GetInt32(0);
                    var bookedSlots = availabilityReader.GetInt32(1);
                    dashboard.UtilizationRate = totalSlots > 0 ? (double)bookedSlots / totalSlots * 100 : 0;
                }

                return Ok(dashboard);
            }
            catch (Exception ex)
            {
                return BadRequest($"Error retrieving dashboard data: {ex.Message}");
            }
        }

        [HttpGet("{teacherId}/reports/earnings")]
        public async Task<ActionResult<List<MonthlyEarnings>>> GetEarningsReport(int teacherId, 
            [FromQuery] DateTime? startDate, [FromQuery] DateTime? endDate)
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
                verifyCommand.CommandText = "SELECT Id FROM EnhancedTeachers WHERE Id = @TeacherId AND UserId = @UserId";
                verifyCommand.Parameters.AddWithValue("@TeacherId", teacherId);
                verifyCommand.Parameters.AddWithValue("@UserId", userId);
                
                var teacherExists = await verifyCommand.ExecuteScalarAsync();
                if (teacherExists == null)
                {
                    return Forbid();
                }

                var command = connection.CreateCommand();
                var whereClause = "WHERE TeacherId = @TeacherId AND Status = 'completed'";
                command.Parameters.AddWithValue("@TeacherId", teacherId);
                
                if (startDate.HasValue)
                {
                    whereClause += " AND StartDateTime >= @StartDate";
                    command.Parameters.AddWithValue("@StartDate", startDate.Value);
                }
                
                if (endDate.HasValue)
                {
                    whereClause += " AND StartDateTime <= @EndDate";
                    command.Parameters.AddWithValue("@EndDate", endDate.Value);
                }
                
                command.CommandText = $@"
                    SELECT 
                        strftime('%Y-%m', StartDateTime) as Month,
                        COUNT(*) as LessonsCount,
                        SUM(AppliedRate) as Earnings,
                        AVG(AppliedRate) as AverageRate
                    FROM EnhancedLessons 
                    {whereClause}
                    GROUP BY strftime('%Y-%m', StartDateTime)
                    ORDER BY Month DESC";

                var earnings = new List<MonthlyEarnings>();
                using var reader = await command.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    earnings.Add(new MonthlyEarnings
                    {
                        Month = reader.GetString(0),
                        LessonsCount = reader.GetInt32(1),
                        Earnings = reader.GetDecimal(2),
                        AverageRate = reader.GetDecimal(3)
                    });
                }

                return Ok(earnings);
            }
            catch (Exception ex)
            {
                return BadRequest($"Error retrieving earnings report: {ex.Message}");
            }
        }
    }

    public class TeacherDashboardData
    {
        public List<DashboardLesson> UpcomingLessons { get; set; } = new();
        public int TotalLessons { get; set; }
        public decimal TotalEarnings { get; set; }
        public decimal AverageRate { get; set; }
        public double UtilizationRate { get; set; }
        public List<MonthlyEarnings> MonthlyEarnings { get; set; } = new();
    }

    public class DashboardLesson
    {
        public int Id { get; set; }
        public int StudentId { get; set; }
        public string InstrumentName { get; set; } = string.Empty;
        public DateTime StartDateTime { get; set; }
        public DateTime EndDateTime { get; set; }
        public int DurationMinutes { get; set; }
        public string Status { get; set; } = string.Empty;
        public decimal AppliedRate { get; set; }
        public string LessonType { get; set; } = string.Empty;
    }

    public class MonthlyEarnings
    {
        public string Month { get; set; } = string.Empty;
        public int LessonsCount { get; set; }
        public decimal Earnings { get; set; }
        public decimal AverageRate { get; set; }
    }
}
