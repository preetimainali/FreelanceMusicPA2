using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using FreelanceMusic.API.Services;

namespace FreelanceMusic.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class ReportsController : ControllerBase
    {
        private readonly DatabaseService _dbService;

        public ReportsController(DatabaseService dbService)
        {
            _dbService = dbService;
        }

        // GET /api/reports/revenue - Revenue per quarter
        [HttpGet("revenue")]
        public async Task<ActionResult<object>> GetRevenueReport()
        {
            try
            {
                using var connection = await _dbService.GetConnectionAsync();
                var command = connection.CreateCommand();
                command.CommandText = @"
                    SELECT 
                        CASE 
                            WHEN strftime('%m', l.DateTime) IN ('01', '02', '03') THEN 'Q1'
                            WHEN strftime('%m', l.DateTime) IN ('04', '05', '06') THEN 'Q2'
                            WHEN strftime('%m', l.DateTime) IN ('07', '08', '09') THEN 'Q3'
                            WHEN strftime('%m', l.DateTime) IN ('10', '11', '12') THEN 'Q4'
                        END as Quarter,
                        COUNT(*) as LessonCount,
                        SUM(COALESCE(t.CustomRate, t.Rate)) as TotalRevenue
                    FROM Lessons l
                    JOIN Teachers t ON l.TeacherId = t.Id
                    WHERE l.StudentId IS NOT NULL
                    GROUP BY Quarter
                    ORDER BY Quarter";

                var quarters = new List<object>();
                using var reader = await command.ExecuteReaderAsync();
                
                while (await reader.ReadAsync())
                {
                    quarters.Add(new
                    {
                        Quarter = reader.GetString(0),
                        LessonCount = reader.GetInt32(1),
                        TotalRevenue = reader.GetDecimal(2)
                    });
                }

                return Ok(quarters);
            }
            catch (Exception ex)
            {
                return BadRequest($"Error retrieving revenue report: {ex.Message}");
            }
        }

        // GET /api/reports/popular-instruments - Popular instruments
        [HttpGet("popular-instruments")]
        public async Task<ActionResult<IEnumerable<object>>> GetPopularInstruments()
        {
            try
            {
                using var connection = await _dbService.GetConnectionAsync();
                var command = connection.CreateCommand();
                command.CommandText = @"
                    SELECT Instrument, COUNT(*) as LessonCount
                    FROM Lessons
                    WHERE StudentId IS NOT NULL
                    GROUP BY Instrument
                    ORDER BY LessonCount DESC";

                var instruments = new List<object>();
                using var reader = await command.ExecuteReaderAsync();
                
                while (await reader.ReadAsync())
                {
                    instruments.Add(new
                    {
                        Instrument = reader.GetString(0),
                        LessonCount = reader.GetInt32(1)
                    });
                }

                return Ok(instruments);
            }
            catch (Exception ex)
            {
                return BadRequest($"Error retrieving popular instruments: {ex.Message}");
            }
        }

        // GET /api/reports/lessons-booked - Lessons booked table
        [HttpGet("lessons-booked")]
        public async Task<ActionResult<IEnumerable<object>>> GetLessonsBooked()
        {
            try
            {
                using var connection = await _dbService.GetConnectionAsync();
                var command = connection.CreateCommand();
                command.CommandText = @"
                    SELECT 
                        l.Id,
                        t.Name as TeacherName,
                        s.Name as StudentName,
                        l.Instrument,
                        l.DateTime,
                        l.Type
                    FROM Lessons l
                    JOIN Teachers t ON l.TeacherId = t.Id
                    LEFT JOIN Students s ON l.StudentId = s.Id
                    WHERE l.StudentId IS NOT NULL
                    ORDER BY l.DateTime DESC";

                var lessons = new List<object>();
                using var reader = await command.ExecuteReaderAsync();
                
                while (await reader.ReadAsync())
                {
                    lessons.Add(new
                    {
                        Id = reader.GetInt32(0),
                        TeacherName = reader.GetString(1),
                        StudentName = reader.GetString(2),
                        Instrument = reader.GetString(3),
                        DateTime = reader.GetString(4),
                        Type = reader.GetString(5)
                    });
                }

                return Ok(lessons);
            }
            catch (Exception ex)
            {
                return BadRequest($"Error retrieving lessons booked: {ex.Message}");
            }
        }

        // GET /api/reports/repeat-lessons - Percentage of repeat lessons
        [HttpGet("repeat-lessons")]
        public async Task<ActionResult<object>> GetRepeatLessonsPercentage()
        {
            try
            {
                using var connection = await _dbService.GetConnectionAsync();
                var command = connection.CreateCommand();
                command.CommandText = @"
                    WITH StudentLessonCounts AS (
                        SELECT StudentId, COUNT(*) as LessonCount
                        FROM Lessons
                        WHERE StudentId IS NOT NULL
                        GROUP BY StudentId
                    )
                    SELECT 
                        COUNT(*) as TotalStudents,
                        SUM(CASE WHEN LessonCount > 1 THEN 1 ELSE 0 END) as RepeatStudents,
                        ROUND(
                            (SUM(CASE WHEN LessonCount > 1 THEN 1 ELSE 0 END) * 100.0) / COUNT(*), 
                            2
                        ) as RepeatPercentage
                    FROM StudentLessonCounts";

                using var reader = await command.ExecuteReaderAsync();
                
                if (await reader.ReadAsync())
                {
                    var result = new
                    {
                        TotalStudents = reader.GetInt32(0),
                        RepeatStudents = reader.GetInt32(1),
                        RepeatPercentage = reader.GetDecimal(2)
                    };
                    return Ok(result);
                }

                return Ok(new { TotalStudents = 0, RepeatStudents = 0, RepeatPercentage = 0m });
            }
            catch (Exception ex)
            {
                return BadRequest($"Error retrieving repeat lessons percentage: {ex.Message}");
            }
        }

        // GET /api/reports/revenue-by-instrument - Top instruments contributing 50% revenue
        [HttpGet("revenue-by-instrument")]
        public async Task<ActionResult<IEnumerable<object>>> GetRevenueByInstrument()
        {
            try
            {
                using var connection = await _dbService.GetConnectionAsync();
                var command = connection.CreateCommand();
                command.CommandText = @"
                    WITH InstrumentRevenue AS (
                        SELECT 
                            l.Instrument,
                            SUM(COALESCE(t.CustomRate, t.Rate)) as Revenue
                        FROM Lessons l
                        JOIN Teachers t ON l.TeacherId = t.Id
                        WHERE l.StudentId IS NOT NULL
                        GROUP BY l.Instrument
                        ORDER BY Revenue DESC
                    ),
                    TotalRevenue AS (
                        SELECT SUM(Revenue) as Total FROM InstrumentRevenue
                    )
                    SELECT 
                        ir.Instrument,
                        ir.Revenue,
                        ROUND((ir.Revenue * 100.0) / tr.Total, 2) as Percentage
                    FROM InstrumentRevenue ir, TotalRevenue tr
                    ORDER BY ir.Revenue DESC";

                var instruments = new List<object>();
                using var reader = await command.ExecuteReaderAsync();
                
                while (await reader.ReadAsync())
                {
                    instruments.Add(new
                    {
                        Instrument = reader.GetString(0),
                        Revenue = reader.GetDecimal(1),
                        Percentage = reader.GetDecimal(2)
                    });
                }

                return Ok(instruments);
            }
            catch (Exception ex)
            {
                return BadRequest($"Error retrieving revenue by instrument: {ex.Message}");
            }
        }

        // GET /api/reports/revenue-by-student - Top students contributing 50% revenue
        [HttpGet("revenue-by-student")]
        public async Task<ActionResult<IEnumerable<object>>> GetRevenueByStudent()
        {
            try
            {
                using var connection = await _dbService.GetConnectionAsync();
                var command = connection.CreateCommand();
                command.CommandText = @"
                    WITH StudentRevenue AS (
                        SELECT 
                            s.Name as StudentName,
                            SUM(COALESCE(t.CustomRate, t.Rate)) as Revenue
                        FROM Lessons l
                        JOIN Teachers t ON l.TeacherId = t.Id
                        JOIN Students s ON l.StudentId = s.Id
                        WHERE l.StudentId IS NOT NULL
                        GROUP BY s.Id, s.Name
                        ORDER BY Revenue DESC
                    ),
                    TotalRevenue AS (
                        SELECT SUM(Revenue) as Total FROM StudentRevenue
                    )
                    SELECT 
                        sr.StudentName,
                        sr.Revenue,
                        ROUND((sr.Revenue * 100.0) / tr.Total, 2) as Percentage
                    FROM StudentRevenue sr, TotalRevenue tr
                    ORDER BY sr.Revenue DESC";

                var students = new List<object>();
                using var reader = await command.ExecuteReaderAsync();
                
                while (await reader.ReadAsync())
                {
                    students.Add(new
                    {
                        StudentName = reader.GetString(0),
                        Revenue = reader.GetDecimal(1),
                        Percentage = reader.GetDecimal(2)
                    });
                }

                return Ok(students);
            }
            catch (Exception ex)
            {
                return BadRequest($"Error retrieving revenue by student: {ex.Message}");
            }
        }

        // GET /api/reports/users-joined - Total students and teachers
        [HttpGet("users-joined")]
        public async Task<ActionResult<object>> GetUsersJoined()
        {
            try
            {
                using var connection = await _dbService.GetConnectionAsync();
                var command = connection.CreateCommand();
                command.CommandText = @"
                    SELECT 
                        (SELECT COUNT(*) FROM Students) as TotalStudents,
                        (SELECT COUNT(*) FROM Teachers) as TotalTeachers";

                using var reader = await command.ExecuteReaderAsync();
                
                if (await reader.ReadAsync())
                {
                    var result = new
                    {
                        TotalStudents = reader.GetInt32(0),
                        TotalTeachers = reader.GetInt32(1)
                    };
                    return Ok(result);
                }

                return Ok(new { TotalStudents = 0, TotalTeachers = 0 });
            }
            catch (Exception ex)
            {
                return BadRequest($"Error retrieving users joined: {ex.Message}");
            }
        }
    }
}
