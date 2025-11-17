// Trong file ChatController.cs
using Donation.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;

[Route("api/[controller]")]
[ApiController]
public class ChatController : ControllerBase
{
    private readonly GrabTuThienContext _dbContext;

    public ChatController(GrabTuThienContext dbContext)
    {
        _dbContext = dbContext;
    }

    [HttpGet("History/{receiverId}")]
    public async Task<IActionResult> GetChatHistory(int receiverId)
    {
        var userIdString = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (userIdString == null || !int.TryParse(userIdString, out int senderId))
        {
            return Unauthorized();
        }

        var idA = Math.Min(senderId, receiverId);
        var idB = Math.Max(senderId, receiverId);

        var conversation = await _dbContext.Conversations
            .FirstOrDefaultAsync(c => c.User1Id == idA && c.User2Id == idB);

        if (conversation == null)
        {
            return Ok(new object[] { });
        }

        var messages = await _dbContext.Messages
            .Where(m => m.ConversationId == conversation.ConversationId)
            .OrderBy(m => m.SentAt)
            .Select(m => new { m.Content, m.SenderId, m.SentAt , m.MessageType })
            .ToListAsync();

        return Ok(messages);
    }
    
    [HttpPost("MarkAsRead")]
    public async Task<IActionResult> MarkMessagesAsRead([FromBody] MarkReadRequest request)
    {
        var currentUserIdString = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (!int.TryParse(currentUserIdString, out int currentUserId))
            return Unauthorized();

        // Bảo vệ: chỉ cho phép currentUserId khớp với request.currentUserId
        if (currentUserId != request.CurrentUserId)
            return Forbid();

        // Tìm cuộc hội thoại giữa 2 người (thứ tự bất kỳ)
        var idA = Math.Min(currentUserId, request.PartnerId);
        var idB = Math.Max(currentUserId, request.PartnerId);

        var conversation = await _dbContext.Conversations
            .FirstOrDefaultAsync(c => c.User1Id == idA && c.User2Id == idB);

        if (conversation == null)
            return Ok(new { success = false, updated = 0, message = "Không tìm thấy cuộc trò chuyện." });

#if NET7_0_OR_GREATER
        var updatedCount = await _dbContext.Messages
            .Where(m => m.ConversationId == conversation.ConversationId
                        && m.SenderId == request.PartnerId
                        && !m.IsRead)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(m => m.IsRead, true)
            );
#else
    var updatedCount = await _dbContext.Database.ExecuteSqlRawAsync(
        "UPDATE Messages SET IsRead = 1 WHERE ConversationId = {0} AND SenderId = {1} AND IsRead = 0",
        conversation.ConversationId, request.PartnerId
    );
#endif

        return Ok(new { success = true, updated = updatedCount });
    }

    public class MarkReadRequest
    {
        public int CurrentUserId { get; set; }
        public int PartnerId { get; set; }
    }
    [HttpGet("PartnerInfo/{id}")]
    public IActionResult PartnerInfo(int id)
    {
        var user = _dbContext.UserAccounts
            .Where(x => x.UserId == id)
            .Select(x => new {
                fullName = x.FullName,
            })
            .FirstOrDefault();

        if (user == null)
            return NotFound();

        return Ok(user);
    }
}