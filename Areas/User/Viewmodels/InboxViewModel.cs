using System;

namespace Donation.Areas.User.ViewModels
{
    public class InboxViewModel
    {
        public int ConversationId { get; set; }
        public int PartnerId { get; set; }
        public string PartnerName { get; set; }
        public string LastMessageContent { get; set; }
        public int LastMessageSenderId { get; set; }
        public DateTime LastMessageTime { get; set; }
        public bool HasUnreadMessages { get; set; }
    }
}