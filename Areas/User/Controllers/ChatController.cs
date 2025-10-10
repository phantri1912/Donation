using Donation.Data;
using Donation.Models; // Sử dụng Message và Conversation Models
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using System.Linq;
using System.Threading.Tasks;

namespace Donation.Areas.User.Controllers
{
    [Area("User")]
    [Authorize]
    public class ChatController : Controller
    {
        private readonly GrabTuThienContext _context;

        public ChatController(GrabTuThienContext context)
        {
            _context = context;
        }

        // GET: User/Chat/Index?receiverId=5
        public async Task<IActionResult> Index(int receiverId)
        {
            var senderIdString = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (senderIdString == null || !int.TryParse(senderIdString, out int senderId))
            {
                return RedirectToAction("Login", "Account", new { Area = "User" });
            }
            if (senderId == receiverId)
            {
                return RedirectToAction("Index", "Inbox"); // Ngăn tự chat với mình
            }

            // 1. Tìm kiếm/Tạo Conversation
            var idA = Math.Min(senderId, receiverId);
            var idB = Math.Max(senderId, receiverId);

            var conversation = await _context.Conversations
                .FirstOrDefaultAsync(c => c.User1Id == idA && c.User2Id == idB);

            if (conversation == null)
            {
                // Tự động tạo conversation nếu chưa có
                conversation = new Conversation { User1Id = idA, User2Id = idB, StartedAt = DateTime.UtcNow };
                _context.Conversations.Add(conversation);
                await _context.SaveChangesAsync();
            }

            // 2. ĐÁNH DẤU TIN NHẮN ĐÃ ĐỌC (LOGIC QUAN TRỌNG)
            // Lấy tất cả tin nhắn gửi bởi đối tác VÀ chưa đọc
            var messagesToMarkAsRead = await _context.Messages
                .Where(m => m.ConversationId == conversation.ConversationId
                         && m.SenderId == receiverId
                         && m.IsRead == false)
                .ToListAsync();

            if (messagesToMarkAsRead.Any())
            {
                messagesToMarkAsRead.ForEach(m => m.IsRead = true);
                await _context.SaveChangesAsync();
            }

            // 3. Tải lịch sử tin nhắn
            var messages = await _context.Messages
                .Where(m => m.ConversationId == conversation.ConversationId)
                .OrderBy(m => m.SentAt)
                .ToListAsync();

            // Lấy tên đối tác để hiển thị trên View
            var receiver = await _context.UserAccounts.FindAsync(receiverId);

            ViewBag.ReceiverId = receiverId;
            ViewBag.ReceiverName = receiver?.FullName ?? $"User ID: {receiverId}";

            return View(messages);
        }
    }
}