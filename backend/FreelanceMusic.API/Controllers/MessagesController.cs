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
    public class MessagesController : ControllerBase
    {
        private readonly DatabaseService _dbService;

        public MessagesController(DatabaseService dbService)
        {
            _dbService = dbService;
        }

        [HttpGet("thread/{threadId}")]
        public async Task<ActionResult<List<Message>>> GetThreadMessages(int threadId)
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
                
                // Verify user has access to this thread
                var verifyCommand = connection.CreateCommand();
                verifyCommand.CommandText = @"
                    SELECT COUNT(*) FROM Messages 
                    WHERE ThreadId = @ThreadId AND (SenderId = @UserId OR RecipientId = @UserId)";
                verifyCommand.Parameters.AddWithValue("@ThreadId", threadId);
                verifyCommand.Parameters.AddWithValue("@UserId", userId);
                
                var hasAccess = await verifyCommand.ExecuteScalarAsync();
                if (Convert.ToInt32(hasAccess) == 0)
                {
                    return Forbid();
                }

                var command = connection.CreateCommand();
                command.CommandText = @"
                    SELECT Id, ThreadId, SenderId, RecipientId, Body, AttachmentUrl, 
                           AttachmentMimeType, AttachmentSize, IsRead, CreatedAt
                    FROM Messages 
                    WHERE ThreadId = @ThreadId
                    ORDER BY CreatedAt ASC";
                command.Parameters.AddWithValue("@ThreadId", threadId);

                var messages = new List<Message>();
                using var reader = await command.ExecuteReaderAsync();
                
                while (await reader.ReadAsync())
                {
                    messages.Add(new Message
                    {
                        Id = reader.GetInt32(0),
                        ThreadId = reader.GetInt32(1),
                        SenderId = reader.GetInt32(2),
                        RecipientId = reader.GetInt32(3),
                        Body = reader.GetString(4),
                        AttachmentUrl = reader.IsDBNull(5) ? null : reader.GetString(5),
                        AttachmentMimeType = reader.IsDBNull(6) ? null : reader.GetString(6),
                        AttachmentSize = reader.IsDBNull(7) ? null : reader.GetInt64(7),
                        IsRead = reader.GetBoolean(8),
                        CreatedAt = reader.GetDateTime(9)
                    });
                }

                return Ok(messages);
            }
            catch (Exception ex)
            {
                return BadRequest($"Error retrieving messages: {ex.Message}");
            }
        }

        [HttpPost("thread/{threadId}")]
        public async Task<ActionResult<Message>> SendMessage(int threadId, [FromBody] SendMessageRequest request)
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
                
                // Verify user has access to this thread
                var verifyCommand = connection.CreateCommand();
                verifyCommand.CommandText = @"
                    SELECT COUNT(*) FROM Messages 
                    WHERE ThreadId = @ThreadId AND (SenderId = @UserId OR RecipientId = @UserId)";
                verifyCommand.Parameters.AddWithValue("@ThreadId", threadId);
                verifyCommand.Parameters.AddWithValue("@UserId", userId);
                
                var hasAccess = await verifyCommand.ExecuteScalarAsync();
                if (Convert.ToInt32(hasAccess) == 0)
                {
                    return Forbid();
                }

                // Get recipient ID from thread
                var recipientCommand = connection.CreateCommand();
                recipientCommand.CommandText = @"
                    SELECT CASE 
                        WHEN SenderId = @UserId THEN RecipientId 
                        ELSE SenderId 
                    END as RecipientId
                    FROM Messages 
                    WHERE ThreadId = @ThreadId 
                    LIMIT 1";
                recipientCommand.Parameters.AddWithValue("@ThreadId", threadId);
                recipientCommand.Parameters.AddWithValue("@UserId", userId);
                
                var recipientId = await recipientCommand.ExecuteScalarAsync();
                if (recipientId == null)
                {
                    return BadRequest("Invalid thread");
                }

                var command = connection.CreateCommand();
                command.CommandText = @"
                    INSERT INTO Messages (
                        ThreadId, SenderId, RecipientId, Body, AttachmentUrl,
                        AttachmentMimeType, AttachmentSize, IsRead, CreatedAt
                    )
                    VALUES (
                        @ThreadId, @SenderId, @RecipientId, @Body, @AttachmentUrl,
                        @AttachmentMimeType, @AttachmentSize, @IsRead, @CreatedAt
                    );
                    SELECT last_insert_rowid();";
                
                command.Parameters.AddWithValue("@ThreadId", threadId);
                command.Parameters.AddWithValue("@SenderId", userId);
                command.Parameters.AddWithValue("@RecipientId", recipientId);
                command.Parameters.AddWithValue("@Body", request.Body);
                command.Parameters.AddWithValue("@AttachmentUrl", request.AttachmentUrl ?? (object)DBNull.Value);
                command.Parameters.AddWithValue("@AttachmentMimeType", request.AttachmentMimeType ?? (object)DBNull.Value);
                command.Parameters.AddWithValue("@AttachmentSize", request.AttachmentSize ?? (object)DBNull.Value);
                command.Parameters.AddWithValue("@IsRead", false);
                command.Parameters.AddWithValue("@CreatedAt", DateTime.UtcNow);

                var messageId = await command.ExecuteScalarAsync();

                return CreatedAtAction(nameof(GetThreadMessages), new { threadId = threadId }, 
                    new { id = messageId, message = "Message sent successfully" });
            }
            catch (Exception ex)
            {
                return BadRequest($"Error sending message: {ex.Message}");
            }
        }

        [HttpPost("thread")]
        public async Task<ActionResult<int>> CreateThread([FromBody] CreateThreadRequest request)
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
                
                // Check if thread already exists
                var checkCommand = connection.CreateCommand();
                checkCommand.CommandText = @"
                    SELECT DISTINCT ThreadId FROM Messages 
                    WHERE (SenderId = @UserId AND RecipientId = @RecipientId) 
                       OR (SenderId = @RecipientId AND RecipientId = @UserId)";
                checkCommand.Parameters.AddWithValue("@UserId", userId);
                checkCommand.Parameters.AddWithValue("@RecipientId", request.RecipientId);
                
                var existingThreadId = await checkCommand.ExecuteScalarAsync();
                if (existingThreadId != null)
                {
                    return Ok(new { threadId = existingThreadId });
                }

                // Create new thread by sending first message
                var command = connection.CreateCommand();
                command.CommandText = @"
                    INSERT INTO Messages (
                        ThreadId, SenderId, RecipientId, Body, IsRead, CreatedAt
                    )
                    VALUES (
                        @ThreadId, @SenderId, @RecipientId, @Body, @IsRead, @CreatedAt
                    );
                    SELECT last_insert_rowid();";
                
                var threadId = DateTime.UtcNow.Ticks; // Simple thread ID generation
                command.Parameters.AddWithValue("@ThreadId", threadId);
                command.Parameters.AddWithValue("@SenderId", userId);
                command.Parameters.AddWithValue("@RecipientId", request.RecipientId);
                command.Parameters.AddWithValue("@Body", request.InitialMessage);
                command.Parameters.AddWithValue("@IsRead", false);
                command.Parameters.AddWithValue("@CreatedAt", DateTime.UtcNow);

                var messageId = await command.ExecuteScalarAsync();

                return CreatedAtAction(nameof(GetThreadMessages), new { threadId = threadId }, 
                    new { threadId = threadId, messageId = messageId });
            }
            catch (Exception ex)
            {
                return BadRequest($"Error creating thread: {ex.Message}");
            }
        }

        [HttpPatch("{messageId}/read")]
        public async Task<ActionResult> MarkAsRead(int messageId)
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
                
                // Verify message belongs to current user
                var verifyCommand = connection.CreateCommand();
                verifyCommand.CommandText = "SELECT RecipientId FROM Messages WHERE Id = @MessageId";
                verifyCommand.Parameters.AddWithValue("@MessageId", messageId);
                
                var recipientId = await verifyCommand.ExecuteScalarAsync();
                if (recipientId == null || Convert.ToInt32(recipientId) != userId)
                {
                    return Forbid();
                }

                var command = connection.CreateCommand();
                command.CommandText = "UPDATE Messages SET IsRead = 1 WHERE Id = @MessageId";
                command.Parameters.AddWithValue("@MessageId", messageId);

                var rowsAffected = await command.ExecuteNonQueryAsync();
                
                if (rowsAffected > 0)
                {
                    return Ok(new { message = "Message marked as read" });
                }

                return NotFound($"Message with ID {messageId} not found");
            }
            catch (Exception ex)
            {
                return BadRequest($"Error marking message as read: {ex.Message}");
            }
        }
    }

    public class SendMessageRequest
    {
        public string Body { get; set; } = string.Empty;
        public string? AttachmentUrl { get; set; }
        public string? AttachmentMimeType { get; set; }
        public long? AttachmentSize { get; set; }
    }

    public class CreateThreadRequest
    {
        public int RecipientId { get; set; }
        public string InitialMessage { get; set; } = string.Empty;
    }
}
