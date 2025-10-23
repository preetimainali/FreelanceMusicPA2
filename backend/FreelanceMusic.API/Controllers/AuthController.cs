using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using FreelanceMusic.API.Models;
using FreelanceMusic.API.Services;
using System.Security.Cryptography;
using System.Text;

namespace FreelanceMusic.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AuthController : ControllerBase
    {
        private readonly DatabaseService _dbService;
        private readonly JwtService _jwtService;

        public AuthController(DatabaseService dbService, JwtService jwtService)
        {
            _dbService = dbService;
            _jwtService = jwtService;
        }

        [HttpPost("register")]
        public async Task<ActionResult<object>> Register([FromBody] RegisterRequest request)
        {
            try
            {
                // Validate request
                if (string.IsNullOrEmpty(request.Email) || string.IsNullOrEmpty(request.Password) ||
                    string.IsNullOrEmpty(request.FirstName) || string.IsNullOrEmpty(request.LastName))
                {
                    return BadRequest("All required fields must be provided");
                }

                // Check if user already exists
                using var connection = await _dbService.GetConnectionAsync();
                var checkCommand = connection.CreateCommand();
                checkCommand.CommandText = "SELECT Id FROM Users WHERE Email = @Email";
                checkCommand.Parameters.AddWithValue("@Email", request.Email.ToLower());

                using var reader = await checkCommand.ExecuteReaderAsync();
                if (await reader.ReadAsync())
                {
                    return BadRequest("User with this email already exists");
                }

                // Hash password
                var passwordHash = HashPassword(request.Password);

                // Generate email confirmation token
                var confirmationToken = GenerateToken();
                var confirmationExpiry = DateTime.UtcNow.AddHours(24);

                // Create user
                var insertCommand = connection.CreateCommand();
                insertCommand.CommandText = @"
                    INSERT INTO Users (Email, PasswordHash, FirstName, LastName, Phone, Role, AcquisitionSource, IsEmailConfirmed, EmailConfirmationToken, EmailConfirmationTokenExpiry, CreatedAt)
                    VALUES (@Email, @PasswordHash, @FirstName, @LastName, @Phone, @Role, @AcquisitionSource, @IsEmailConfirmed, @EmailConfirmationToken, @EmailConfirmationTokenExpiry, @CreatedAt);
                    SELECT last_insert_rowid();";

                insertCommand.Parameters.AddWithValue("@Email", request.Email.ToLower());
                insertCommand.Parameters.AddWithValue("@PasswordHash", passwordHash);
                insertCommand.Parameters.AddWithValue("@FirstName", request.FirstName);
                insertCommand.Parameters.AddWithValue("@LastName", request.LastName);
                insertCommand.Parameters.AddWithValue("@Phone", request.Phone ?? (object)DBNull.Value);
                insertCommand.Parameters.AddWithValue("@Role", request.Role);
                insertCommand.Parameters.AddWithValue("@AcquisitionSource", request.AcquisitionSource ?? (object)DBNull.Value);
                insertCommand.Parameters.AddWithValue("@IsEmailConfirmed", false);
                insertCommand.Parameters.AddWithValue("@EmailConfirmationToken", confirmationToken);
                insertCommand.Parameters.AddWithValue("@EmailConfirmationTokenExpiry", confirmationExpiry);
                insertCommand.Parameters.AddWithValue("@CreatedAt", DateTime.UtcNow);

                var userId = await insertCommand.ExecuteScalarAsync();

                // TODO: Send confirmation email
                // For now, we'll simulate email confirmation
                var confirmCommand = connection.CreateCommand();
                confirmCommand.CommandText = "UPDATE Users SET IsEmailConfirmed = 1 WHERE Id = @Id";
                confirmCommand.Parameters.AddWithValue("@Id", userId);
                await confirmCommand.ExecuteNonQueryAsync();

                return Ok(new { 
                    message = "User registered successfully. Please check your email for confirmation.",
                    userId = userId,
                    confirmationToken = confirmationToken // Remove in production
                });
            }
            catch (Exception ex)
            {
                return BadRequest($"Error registering user: {ex.Message}");
            }
        }

        [HttpPost("login")]
        public async Task<ActionResult<object>> Login([FromBody] LoginRequest request)
        {
            try
            {
                using var connection = await _dbService.GetConnectionAsync();
                var command = connection.CreateCommand();
                command.CommandText = @"
                    SELECT Id, Email, PasswordHash, FirstName, LastName, Phone, Role, IsEmailConfirmed, IsActive
                    FROM Users 
                    WHERE Email = @Email AND IsActive = 1";

                command.Parameters.AddWithValue("@Email", request.Email.ToLower());

                using var reader = await command.ExecuteReaderAsync();
                
                if (await reader.ReadAsync())
                {
                    var userId = reader.GetInt32(0);
                    var email = reader.GetString(1);
                    var passwordHash = reader.GetString(2);
                    var firstName = reader.GetString(3);
                    var lastName = reader.GetString(4);
                    var phone = reader.IsDBNull(5) ? null : reader.GetString(5);
                    var role = reader.GetString(6);
                    var isEmailConfirmed = reader.GetBoolean(7);
                    var isActive = reader.GetBoolean(8);

                    if (!isEmailConfirmed)
                    {
                        return BadRequest(new { message = "Please confirm your email before logging in" });
                    }

                    if (!VerifyPassword(request.Password, passwordHash))
                    {
                        return BadRequest(new { message = "Invalid credentials" });
                    }

                    // Update last login
                    await reader.CloseAsync();
                    var updateCommand = connection.CreateCommand();
                    updateCommand.CommandText = "UPDATE Users SET LastLoginAt = @LastLoginAt WHERE Id = @Id";
                    updateCommand.Parameters.AddWithValue("@LastLoginAt", DateTime.UtcNow);
                    updateCommand.Parameters.AddWithValue("@Id", userId);
                    await updateCommand.ExecuteNonQueryAsync();

                    // Create user object for token
                    var user = new User
                    {
                        Id = userId,
                        Email = email,
                        FirstName = firstName,
                        LastName = lastName,
                        Phone = phone,
                        Role = role
                    };

                    var token = _jwtService.GenerateToken(user);

                    return Ok(new
                    {
                        token = token,
                        user = new
                        {
                            id = user.Id,
                            email = user.Email,
                            firstName = user.FirstName,
                            lastName = user.LastName,
                            phone = user.Phone,
                            role = user.Role
                        }
                    });
                }

                return BadRequest(new { message = "Invalid credentials" });
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = $"Error logging in: {ex.Message}" });
            }
        }

        [HttpPost("forgot-password")]
        public async Task<ActionResult<object>> ForgotPassword([FromBody] ForgotPasswordRequest request)
        {
            try
            {
                using var connection = await _dbService.GetConnectionAsync();
                var command = connection.CreateCommand();
                command.CommandText = "SELECT Id FROM Users WHERE Email = @Email AND IsActive = 1";
                command.Parameters.AddWithValue("@Email", request.Email.ToLower());

                using var reader = await command.ExecuteReaderAsync();
                
                if (await reader.ReadAsync())
                {
                    var userId = reader.GetInt32(0);
                    await reader.CloseAsync();

                    // Generate reset token
                    var resetToken = GenerateToken();
                    var resetExpiry = DateTime.UtcNow.AddHours(1);

                    // Update user with reset token
                    var updateCommand = connection.CreateCommand();
                    updateCommand.CommandText = @"
                        UPDATE Users 
                        SET PasswordResetToken = @ResetToken, PasswordResetTokenExpiry = @ResetExpiry 
                        WHERE Id = @Id";
                    updateCommand.Parameters.AddWithValue("@ResetToken", resetToken);
                    updateCommand.Parameters.AddWithValue("@ResetExpiry", resetExpiry);
                    updateCommand.Parameters.AddWithValue("@Id", userId);
                    await updateCommand.ExecuteNonQueryAsync();

                    // TODO: Send reset email
                    return Ok(new { 
                        message = "Password reset email sent",
                        resetToken = resetToken // Remove in production
                    });
                }

                return Ok(new { message = "If the email exists, a reset link has been sent" });
            }
            catch (Exception ex)
            {
                return BadRequest($"Error processing forgot password: {ex.Message}");
            }
        }

        private string HashPassword(string password)
        {
            using var sha256 = SHA256.Create();
            var hashedBytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(password + "salt"));
            return Convert.ToBase64String(hashedBytes);
        }

        private bool VerifyPassword(string password, string hash)
        {
            var hashedPassword = HashPassword(password);
            return hashedPassword == hash;
        }

        private string GenerateToken()
        {
            return Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));
        }
    }

    public class RegisterRequest
    {
        public string Email { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
        public string FirstName { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;
        public string? Phone { get; set; }
        public string Role { get; set; } = "student";
        public string? AcquisitionSource { get; set; }
    }

    public class LoginRequest
    {
        public string Email { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
    }

    public class ForgotPasswordRequest
    {
        public string Email { get; set; } = string.Empty;
    }
}
