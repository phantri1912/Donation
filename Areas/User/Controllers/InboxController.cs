using Donation.Data;
using Donation.Areas.User.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using System.Linq;
using System.Threading.Tasks;
using System.Collections.Generic;
using System;
using Donation.Data.Models;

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
                // Trả về lỗi nếu người dùng chưa đăng nhập hoặc không có ID
                return RedirectToAction("Login", "Account", new { Area = "User" });
            }

            // 1. Lấy tất cả Conversation mà người dùng hiện tại tham gia
            var conversations = await _context.Conversations
                .Include(c => c.User1)
                .Include(c => c.User2)
                .Where(c => c.User1Id == currentUserId || c.User2Id == currentUserId)
                .ToListAsync();

            var inboxList = new List<InboxViewModel>();

            foreach (var conv in conversations)
            {
                // Xác định đối tác trò chuyện
                var partner = (conv.User1Id == currentUserId) ? conv.User2 : conv.User1;

                // 2. Lấy tin nhắn cuối cùng của cuộc trò chuyện này
                var lastMessage = await _context.Messages
                    .Where(m => m.ConversationId == conv.ConversationId)
                    .OrderByDescending(m => m.SentAt)
                    .FirstOrDefaultAsync();

                // 3. Đếm tin nhắn chưa đọc (chỉ tính tin nhắn đối tác gửi)
                var unreadCount = await _context.Messages
                    .Where(m => m.ConversationId == conv.ConversationId
                             && m.IsRead == false
                             && m.SenderId != currentUserId)
                    .CountAsync();
                
                inboxList.Add(new InboxViewModel
                {
                    ConversationId = conv.ConversationId,
                    PartnerId = partner.UserId,
                    PartnerName = partner.FullName ?? $"User ID: {partner.UserId}",
                    LastMessageContent =lastMessage?.MessageType== "CHAT"? lastMessage.Content:"ảnh",
                    LastMessageSenderId = lastMessage?.SenderId ?? 0,
                    LastMessageTime = lastMessage?.SentAt ?? conv.StartedAt,
                    HasUnreadMessages = (unreadCount > 0)
                });
            }

            // Sắp xếp danh sách inbox theo thời gian tin nhắn cuối cùng (từ mới nhất đến cũ nhất)
            inboxList = inboxList.OrderByDescending(i => i.LastMessageTime).ToList();

            return View(inboxList);
        }
        public async Task<IActionResult> StartChat(int partnerId)
        {
            // Lấy UserID hiện tại
            var currentUserIdString = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (!int.TryParse(currentUserIdString, out int currentUserId))
            {
                // Chưa đăng nhập -> chuyển tới trang Login
                return RedirectToAction("Login", "Account", new { Area = "User" });
            }

            if (partnerId == currentUserId)
            {
                // Không cho chat với chính mình
                return RedirectToAction("Index");
            }

            // Kiểm tra xem đã có conversation giữa 2 người chưa
            var conversation = await _context.Conversations
                .FirstOrDefaultAsync(c =>
                    (c.User1Id == currentUserId && c.User2Id == partnerId) ||
                    (c.User1Id == partnerId && c.User2Id == currentUserId));

            if (conversation == null)
            {
                // Chưa có -> tạo mới
                // Sắp xếp ID để thỏa constraint CK_Conversation_UserOrder (User1Id < User2Id)
                int u1 = Math.Min(currentUserId, partnerId);
                int u2 = Math.Max(currentUserId, partnerId);

                conversation = new Conversation
                {
                    User1Id = u1,
                    User2Id = u2,
                    StartedAt = DateTime.Now
                };

                _context.Conversations.Add(conversation);
                await _context.SaveChangesAsync();
            }

            // Chuyển hướng sang Inbox và mở conversation vừa chọn
            return RedirectToAction("Index", new { conversationId = conversation.ConversationId });
        }


    }

}