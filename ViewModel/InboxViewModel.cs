using System;
using System.Collections.Generic;

namespace Donation.ViewModel
{

    public class InboxViewModel
    {
        public int ConversationId { get; set; }
        public int PartnerId { get; set; } // ID của người chat cùng
        public string PartnerName { get; set; } // Tên của người chat cùng
        public string? LastMessageContent { get; set; } // Tin nhắn cuối cùng (có thể null)
        public DateTime LastMessageTime { get; set; }
        public bool HasUnreadMessages { get; set; } // Trạng thái tin nhắn chưa đọc
    }
}
