using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using FreelanceMusic.API.Models;
using FreelanceMusic.API.Services;

namespace FreelanceMusic.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class PaymentsController : ControllerBase
    {
        private readonly DatabaseService _dbService;

        public PaymentsController(DatabaseService dbService)
        {
            _dbService = dbService;
        }

        // POST /api/payments - Verify student card
        [HttpPost]
        public async Task<ActionResult<Payment>> CreatePayment([FromBody] Payment payment)
        {
            try
            {
                // Simple card validation (in real app, use proper payment processor)
                bool isValid = ValidateCard(payment.CardNumber, payment.ExpirationDate);
                payment.IsValid = isValid;

                using var connection = await _dbService.GetConnectionAsync();
                var command = connection.CreateCommand();
                command.CommandText = @"
                    INSERT INTO Payments (StudentId, CardNumber, ExpirationDate, IsValid)
                    VALUES (@StudentId, @CardNumber, @ExpirationDate, @IsValid);
                    SELECT last_insert_rowid();";
                
                command.Parameters.AddWithValue("@StudentId", payment.StudentId);
                command.Parameters.AddWithValue("@CardNumber", payment.CardNumber);
                command.Parameters.AddWithValue("@ExpirationDate", payment.ExpirationDate);
                command.Parameters.AddWithValue("@IsValid", isValid);

                var id = await command.ExecuteScalarAsync();
                payment.Id = Convert.ToInt32(id);

                return CreatedAtAction(nameof(GetPayment), new { id = payment.Id }, payment);
            }
            catch (Exception ex)
            {
                return BadRequest($"Error creating payment: {ex.Message}");
            }
        }

        // GET /api/payments/student/{id} - View payment info for student
        [HttpGet("student/{id}")]
        public async Task<ActionResult<IEnumerable<Payment>>> GetPaymentsByStudent(int id)
        {
            try
            {
                using var connection = await _dbService.GetConnectionAsync();
                var command = connection.CreateCommand();
                command.CommandText = "SELECT * FROM Payments WHERE StudentId = @StudentId ORDER BY Id DESC";
                command.Parameters.AddWithValue("@StudentId", id);

                var payments = new List<Payment>();
                using var reader = await command.ExecuteReaderAsync();
                
                while (await reader.ReadAsync())
                {
                    payments.Add(new Payment
                    {
                        Id = reader.GetInt32(0),
                        StudentId = reader.GetInt32(1),
                        CardNumber = reader.GetString(2),
                        ExpirationDate = reader.GetString(3),
                        IsValid = reader.GetBoolean(4)
                    });
                }

                return Ok(payments);
            }
            catch (Exception ex)
            {
                return BadRequest($"Error retrieving payments for student: {ex.Message}");
            }
        }

        // GET /api/payments/{id} - Get specific payment
        [HttpGet("{id}")]
        public async Task<ActionResult<Payment>> GetPayment(int id)
        {
            try
            {
                using var connection = await _dbService.GetConnectionAsync();
                var command = connection.CreateCommand();
                command.CommandText = "SELECT * FROM Payments WHERE Id = @Id";
                command.Parameters.AddWithValue("@Id", id);

                using var reader = await command.ExecuteReaderAsync();
                
                if (await reader.ReadAsync())
                {
                    var payment = new Payment
                    {
                        Id = reader.GetInt32(0),
                        StudentId = reader.GetInt32(1),
                        CardNumber = reader.GetString(2),
                        ExpirationDate = reader.GetString(3),
                        IsValid = reader.GetBoolean(4)
                    };
                    return Ok(payment);
                }

                return NotFound($"Payment with ID {id} not found");
            }
            catch (Exception ex)
            {
                return BadRequest($"Error retrieving payment: {ex.Message}");
            }
        }

        private bool ValidateCard(string cardNumber, string expirationDate)
        {
            // Simple validation - in real app, use proper payment processor
            if (string.IsNullOrEmpty(cardNumber) || string.IsNullOrEmpty(expirationDate))
                return false;

            // Check if card number is 16 digits
            if (cardNumber.Replace(" ", "").Length != 16)
                return false;

            // Check if expiration date is in MM/YY format
            if (expirationDate.Length != 5 || expirationDate[2] != '/')
                return false;

            // Check if expiration date is not in the past
            try
            {
                var parts = expirationDate.Split('/');
                var month = int.Parse(parts[0]);
                var year = int.Parse(parts[1]) + 2000; // Assuming 20XX format
                var expDate = new DateTime(year, month, 1).AddMonths(1).AddDays(-1);
                
                return expDate > DateTime.Now;
            }
            catch
            {
                return false;
            }
        }
    }
}
