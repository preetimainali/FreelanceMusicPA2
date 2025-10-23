using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using FreelanceMusic.API.Models;
using FreelanceMusic.API.Services;

namespace FreelanceMusic.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class TeachersController : ControllerBase
    {
        private readonly DatabaseService _dbService;

        public TeachersController(DatabaseService dbService)
        {
            _dbService = dbService;
        }

        // POST /api/teachers - Create teacher profile
        [HttpPost]
        public async Task<ActionResult<Teacher>> CreateTeacher([FromBody] Teacher teacher)
        {
            try
            {
                using var connection = await _dbService.GetConnectionAsync();
                var command = connection.CreateCommand();
                command.CommandText = @"
                    INSERT INTO Teachers (Name, Instrument, Bio, Contact, Rate, CustomRate)
                    VALUES (@Name, @Instrument, @Bio, @Contact, @Rate, @CustomRate);
                    SELECT last_insert_rowid();";
                
                command.Parameters.AddWithValue("@Name", teacher.Name);
                command.Parameters.AddWithValue("@Instrument", teacher.Instrument);
                command.Parameters.AddWithValue("@Bio", teacher.Bio ?? (object)DBNull.Value);
                command.Parameters.AddWithValue("@Contact", teacher.Contact);
                command.Parameters.AddWithValue("@Rate", teacher.Rate);
                command.Parameters.AddWithValue("@CustomRate", teacher.CustomRate ?? (object)DBNull.Value);

                var id = await command.ExecuteScalarAsync();
                teacher.Id = Convert.ToInt32(id);

                return CreatedAtAction(nameof(GetTeacher), new { id = teacher.Id }, teacher);
            }
            catch (Exception ex)
            {
                return BadRequest($"Error creating teacher: {ex.Message}");
            }
        }

        // GET /api/teachers - List all teachers
        [HttpGet]
        public async Task<ActionResult<IEnumerable<Teacher>>> GetTeachers()
        {
            try
            {
                using var connection = await _dbService.GetConnectionAsync();
                var command = connection.CreateCommand();
                command.CommandText = "SELECT * FROM Teachers ORDER BY Name";

                var teachers = new List<Teacher>();
                using var reader = await command.ExecuteReaderAsync();
                
                while (await reader.ReadAsync())
                {
                    teachers.Add(new Teacher
                    {
                        Id = reader.GetInt32(0),
                        Name = reader.GetString(1),
                        Instrument = reader.GetString(2),
                        Bio = reader.IsDBNull(3) ? null : reader.GetString(3),
                        Contact = reader.GetString(4),
                        Rate = reader.GetDecimal(5),
                        CustomRate = reader.IsDBNull(6) ? null : reader.GetDecimal(6)
                    });
                }

                return Ok(teachers);
            }
            catch (Exception ex)
            {
                return BadRequest($"Error retrieving teachers: {ex.Message}");
            }
        }

        // GET /api/teachers/{id} - Get teacher profile
        [HttpGet("{id}")]
        public async Task<ActionResult<Teacher>> GetTeacher(int id)
        {
            try
            {
                using var connection = await _dbService.GetConnectionAsync();
                var command = connection.CreateCommand();
                command.CommandText = "SELECT * FROM Teachers WHERE Id = @Id";
                command.Parameters.AddWithValue("@Id", id);

                using var reader = await command.ExecuteReaderAsync();
                
                if (await reader.ReadAsync())
                {
                    var teacher = new Teacher
                    {
                        Id = reader.GetInt32(0),
                        Name = reader.GetString(1),
                        Instrument = reader.GetString(2),
                        Bio = reader.IsDBNull(3) ? null : reader.GetString(3),
                        Contact = reader.GetString(4),
                        Rate = reader.GetDecimal(5),
                        CustomRate = reader.IsDBNull(6) ? null : reader.GetDecimal(6)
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

        // PUT /api/teachers/{id} - Update teacher profile
        [HttpPut("{id}")]
        public async Task<ActionResult<Teacher>> UpdateTeacher(int id, [FromBody] Teacher teacher)
        {
            try
            {
                using var connection = await _dbService.GetConnectionAsync();
                var command = connection.CreateCommand();
                command.CommandText = @"
                    UPDATE Teachers 
                    SET Name = @Name, Instrument = @Instrument, Bio = @Bio, 
                        Contact = @Contact, CustomRate = @CustomRate
                    WHERE Id = @Id";
                
                command.Parameters.AddWithValue("@Id", id);
                command.Parameters.AddWithValue("@Name", teacher.Name);
                command.Parameters.AddWithValue("@Instrument", teacher.Instrument);
                command.Parameters.AddWithValue("@Bio", teacher.Bio ?? (object)DBNull.Value);
                command.Parameters.AddWithValue("@Contact", teacher.Contact);
                command.Parameters.AddWithValue("@CustomRate", teacher.CustomRate ?? (object)DBNull.Value);

                var rowsAffected = await command.ExecuteNonQueryAsync();
                
                if (rowsAffected > 0)
                {
                    teacher.Id = id;
                    return Ok(teacher);
                }

                return NotFound($"Teacher with ID {id} not found");
            }
            catch (Exception ex)
            {
                return BadRequest($"Error updating teacher: {ex.Message}");
            }
        }
    }
}
