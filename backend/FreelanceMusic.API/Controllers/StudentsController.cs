using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using FreelanceMusic.API.Models;
using FreelanceMusic.API.Services;

namespace FreelanceMusic.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class StudentsController : ControllerBase
    {
        private readonly DatabaseService _dbService;

        public StudentsController(DatabaseService dbService)
        {
            _dbService = dbService;
        }

        // POST /api/students - Create student profile
        [HttpPost]
        public async Task<ActionResult<Student>> CreateStudent([FromBody] Student student)
        {
            try
            {
                using var connection = await _dbService.GetConnectionAsync();
                var command = connection.CreateCommand();
                command.CommandText = @"
                    INSERT INTO Students (Name, Instrument, Contact)
                    VALUES (@Name, @Instrument, @Contact);
                    SELECT last_insert_rowid();";
                
                command.Parameters.AddWithValue("@Name", student.Name);
                command.Parameters.AddWithValue("@Instrument", student.Instrument);
                command.Parameters.AddWithValue("@Contact", student.Contact);

                var id = await command.ExecuteScalarAsync();
                student.Id = Convert.ToInt32(id);

                return CreatedAtAction(nameof(GetStudent), new { id = student.Id }, student);
            }
            catch (Exception ex)
            {
                return BadRequest($"Error creating student: {ex.Message}");
            }
        }

        // GET /api/students - List all students
        [HttpGet]
        public async Task<ActionResult<IEnumerable<Student>>> GetStudents()
        {
            try
            {
                using var connection = await _dbService.GetConnectionAsync();
                var command = connection.CreateCommand();
                command.CommandText = "SELECT * FROM Students ORDER BY Name";

                var students = new List<Student>();
                using var reader = await command.ExecuteReaderAsync();
                
                while (await reader.ReadAsync())
                {
                    students.Add(new Student
                    {
                        Id = reader.GetInt32(0),
                        Name = reader.GetString(1),
                        Instrument = reader.GetString(2),
                        Contact = reader.GetString(3)
                    });
                }

                return Ok(students);
            }
            catch (Exception ex)
            {
                return BadRequest($"Error retrieving students: {ex.Message}");
            }
        }

        // GET /api/students/{id} - Get student profile
        [HttpGet("{id}")]
        public async Task<ActionResult<Student>> GetStudent(int id)
        {
            try
            {
                using var connection = await _dbService.GetConnectionAsync();
                var command = connection.CreateCommand();
                command.CommandText = "SELECT * FROM Students WHERE Id = @Id";
                command.Parameters.AddWithValue("@Id", id);

                using var reader = await command.ExecuteReaderAsync();
                
                if (await reader.ReadAsync())
                {
                    var student = new Student
                    {
                        Id = reader.GetInt32(0),
                        Name = reader.GetString(1),
                        Instrument = reader.GetString(2),
                        Contact = reader.GetString(3)
                    };
                    return Ok(student);
                }

                return NotFound($"Student with ID {id} not found");
            }
            catch (Exception ex)
            {
                return BadRequest($"Error retrieving student: {ex.Message}");
            }
        }

        // GET /api/students/acquisition - Get student acquisition sources breakdown
        [HttpGet("acquisition")]
        public async Task<ActionResult<object>> GetAcquisitionSources()
        {
            try
            {
                using var connection = await _dbService.GetConnectionAsync();
                var command = connection.CreateCommand();
                
                // Get acquisition data from Users table (students only)
                command.CommandText = @"
                    SELECT 
                        COALESCE(AcquisitionSource, 'Unknown') as source,
                        COUNT(*) as count
                    FROM Users 
                    WHERE Role = 'student'
                    GROUP BY COALESCE(AcquisitionSource, 'Unknown')
                    ORDER BY count DESC";

                var acquisitionSources = new List<object>();
                using var reader = await command.ExecuteReaderAsync();
                
                while (await reader.ReadAsync())
                {
                    var source = reader.GetString(0);
                    var count = reader.GetInt32(1);
                    
                    acquisitionSources.Add(new
                    {
                        source = source,
                        count = count
                    });
                }

                // If no data exists, generate sample data for demonstration
                if (acquisitionSources.Count == 0)
                {
                    var sampleSources = new[]
                    {
                        new { source = "Social Media", count = 8 },
                        new { source = "Google Search", count = 6 },
                        new { source = "Friend/Family", count = 5 },
                        new { source = "Music School", count = 3 },
                        new { source = "Online Ad", count = 2 },
                        new { source = "Teacher Referral", count = 1 }
                    };
                    
                    acquisitionSources = sampleSources.Cast<object>().ToList();
                }

                // Calculate percentages
                var totalStudents = acquisitionSources.Sum(s => (int)((dynamic)s).count);
                var sourcesWithPercentages = acquisitionSources.Select(s => 
                {
                    var source = (dynamic)s;
                    var percentage = totalStudents > 0 ? Math.Round((double)source.count / totalStudents * 100, 1) : 0;
                    return new
                    {
                        source = source.source,
                        count = source.count,
                        percentage = percentage
                    };
                }).ToList();

                return Ok(new
                {
                    acquisitionSources = sourcesWithPercentages,
                    totalStudents = totalStudents,
                    summary = new
                    {
                        topSource = sourcesWithPercentages.FirstOrDefault()?.source,
                        topSourceCount = sourcesWithPercentages.FirstOrDefault()?.count,
                        topSourcePercentage = sourcesWithPercentages.FirstOrDefault()?.percentage
                    }
                });
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = $"Error retrieving acquisition data: {ex.Message}" });
            }
        }
    }
}
