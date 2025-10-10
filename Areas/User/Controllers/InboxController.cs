// Trong Areas/User/Controllers/InboxController.cs

using Donation.Data;
using Donation.Models;
using Donation.ViewModel;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace Donation.Areas.User.Controllers
{
    [Area("User")]
    [Authorize]
    public class InboxController : Controller
    {
        private readonly GrabTuThienContext _context;

        public InboxController(GrabTuThienContext context)
        {
            _context = context;
        }

        // GET: User/Inbox/Index
        public async Task<IActionResult> Index()
        {
            var currentUserIdString = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (!int.TryParse(currentUserIdString, out int currentUserId))
            {
                // Nếu không có ID, chuyển hướng về trang đăng nhập
                return RedirectToAction("Login", "Account", new { Area = "User" });
            }

            // 1. Lấy tất cả Conversation mà người dùng hiện tại tham gia
            var conversations = await _context.Conversations
                .Include(c => c.User1) // Bao gồm thông tin User1
                .Include(c => c.User2) // Bao gồm thông tin User2
                .Where(c => c.User1Id == currentUserId || c.User2Id == currentUserId)
                .ToListAsync();

            var inboxList = new List<InboxViewModel>();

            foreach (var conv in conversations)
            {
                // Xác định đối tác (Partner) trò chuyện
                var partner = (conv.User1Id == currentUserId) ? conv.User2 : conv.User1;

                // 2. Lấy tin nhắn cuối cùng của cuộc trò chuyện này
                var lastMessage = await _context.Messages
                    .Where(m => m.ConversationId == conv.ConversationId)
                    .OrderByDescending(m => m.SentAt)
                    .FirstOrDefaultAsync();

                // 3. Kiểm tra tin nhắn chưa đọc (nếu có)
                // Điều kiện: Tin nhắn chưa đọc (IsRead = 0) VÀ Người gửi không phải là mình
                var unreadCount = await _context.Messages
                    .Where(m => m.ConversationId == conv.ConversationId
                             && m.IsRead == false
                             && m.SenderId != currentUserId)
                    .CountAsync();

                inboxList.Add(new InboxViewModel
                {
                    ConversationId = conv.ConversationId,
                    PartnerId = partner.UserId,
                    PartnerName = partner.FullName ?? partner.FullName, // Dùng FullName nếu có, nếu không dùng Username
                    LastMessageContent = lastMessage?.Content,
                    LastMessageTime = lastMessage?.SentAt ?? conv.StartedAt, // Nếu chưa có tin nhắn, dùng StartedAt
                    HasUnreadMessages = unreadCount > 0
                });
            }

            // Sắp xếp danh sách inbox theo thời gian tin nhắn cuối cùng (từ mới nhất đến cũ nhất)
            inboxList = inboxList.OrderByDescending(i => i.LastMessageTime).ToList();

            return View(inboxList);
        }
    }
}