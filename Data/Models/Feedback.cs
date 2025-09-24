using System;
using System.Collections.Generic;

namespace Donation.Data.Models;

public partial class Feedback
{
    public int FeedbackId { get; set; }

    public int FromUserId { get; set; }

    public int ToUserId { get; set; }

    public int TransactionId { get; set; }

    public int? Rating { get; set; }

    public string? Comment { get; set; }

    public DateTime? CreatedAt { get; set; }

    public virtual User FromUser { get; set; } = null!;

    public virtual User ToUser { get; set; } = null!;

    public virtual Transaction Transaction { get; set; } = null!;
}
