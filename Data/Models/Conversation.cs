using System;
using System.Collections.Generic;

namespace Donation.Data.Models;

public partial class Conversation
{
    public int ConversationId { get; set; }

    public int User1Id { get; set; }

    public int User2Id { get; set; }

    public DateTime StartedAt { get; set; }

    public virtual ICollection<Message> Messages { get; set; } = new List<Message>();

    public virtual UserAccount User1 { get; set; } = null!;

    public virtual UserAccount User2 { get; set; } = null!;
}
