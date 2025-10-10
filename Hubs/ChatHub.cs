using Donation.Data;
using Donation.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace Donation.Hubs
{
    // Yêu cầu người dùng phải đăng nhập để sử dụng Hub này
    [Authorize]
    public class ChatHub : Hub
    {
        private readonly GrabTuThienContext _context;

        public ChatHub(GrabTuThienContext context)
        {
            _context = context;
        }

        // Phương thức được gọi từ Client để gửi tin nhắn
        public async Task SendMessage(int receiverId, string content)
        {
            // Lấy UserID của người gửi (đã xác thực từ Cookie Claims)
            var senderIdString = Context.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (senderIdString == null || !int.TryParse(senderIdString, out int senderId))
            {
                // Nếu không xác định được người gửi, hủy bỏ
                return;
            }

            // Đảm bảo User không tự nhắn tin cho mình
            if (senderId == receiverId) return;

            // 1. Tìm kiếm hoặc Tạo Cuộc trò chuyện (Conversation)
            var conversation = await GetOrCreateConversationAsync(senderId, receiverId);
            if (conversation == null) return;

            // 2. Tạo đối tượng Message mới
            var message = new Message
            {
                ConversationId = conversation.ConversationId,
                SenderId = senderId,
                Content = content,
                SentAt = DateTime.UtcNow,
                IsRead = false
            };

            // 3. Lưu tin nhắn vào DB
            _context.Messages.Add(message);
            await _context.SaveChangesAsync();

            // 4. Gửi tin nhắn real-time đến Client (sử dụng SignalR Groups)
            string groupName = GetGroupName(senderId, receiverId);

            // Gửi tin nhắn đến tất cả mọi người trong nhóm (cả người gửi và người nhận)
            await Clients.Group(groupName).SendAsync("ReceiveMessage", senderId, content, message.SentAt.ToString("HH:mm"));
        }

        // Ghi đè phương thức khi Client kết nối thành công
        public override async Task OnConnectedAsync()
        {
            var senderIdString = Context.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (senderIdString != null && int.TryParse(senderIdString, out int senderId))
            {
                // Khi người dùng kết nối, kiểm tra các cuộc trò chuyện đã tham gia
                var userConversations = await _context.Conversations
                    .Where(c => c.User1Id == senderId || c.User2Id == senderId)
                    .ToListAsync();

                // Đưa người dùng vào tất cả các nhóm chat của họ
                foreach (var conv in userConversations)
                {
                    string groupName = GetGroupName(conv.User1Id, conv.User2Id);
                    await Groups.AddToGroupAsync(Context.ConnectionId, groupName);
                }
            }
            await base.OnConnectedAsync();
        }

        // ========================================================
        // HÀM HỖ TRỢ
        // ========================================================

        // Đảm bảo tên nhóm luôn nhất quán: UserID nhỏ hơn_UserID lớn hơn
        private string GetGroupName(int user1Id, int user2Id)
        {
            var id1 = Math.Min(user1Id, user2Id);
            var id2 = Math.Max(user1Id, user2Id);
            return $"ChatGroup_{id1}_{id2}";
        }

        private async Task<Conversation?> GetOrCreateConversationAsync(int user1Id, int user2Id)
        {
            // Luôn đảm bảo thứ tự User1Id < User2Id để tìm kiếm
            var idA = Math.Min(user1Id, user2Id);
            var idB = Math.Max(user1Id, user2Id);

            var conversation = await _context.Conversations
                .FirstOrDefaultAsync(c => c.User1Id == idA && c.User2Id == idB);

            if (conversation == null)
            {
                // Tạo Conversation mới nếu chưa tồn tại
                conversation = new Conversation
                {
                    User1Id = idA,
                    User2Id = idB,
                    StartedAt = DateTime.UtcNow
                };
                _context.Conversations.Add(conversation);
                await _context.SaveChangesAsync();

                // Đưa cả hai người dùng vào nhóm ngay lập tức
                await Groups.AddToGroupAsync(Context.ConnectionId, GetGroupName(idA, idB));
                // Lưu ý: Người nhận sẽ được thêm vào nhóm khi họ kết nối/tải trang chat của họ
            }
            return conversation;
        }
    }
}