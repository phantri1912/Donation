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
}