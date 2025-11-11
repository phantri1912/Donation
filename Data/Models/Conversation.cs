using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Donation.Data.Models;

public class Conversation
{
    [Key]
    public int ConversationId { get; set; }
    public int User1Id { get; set; }
    public int User2Id { get; set; }
    public DateTime StartedAt { get; set; }

    [ForeignKey(nameof(User1Id))]
    public UserAccount User1 { get; set; } = null!;

    [ForeignKey(nameof(User2Id))]
    public UserAccount User2 { get; set; } = null!;

    public ICollection<Message> Messages { get; set; } = new List<Message>();
}
