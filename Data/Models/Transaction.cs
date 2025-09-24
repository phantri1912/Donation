using System;
using System.Collections.Generic;

namespace Donation.Data.Models;

public partial class Transaction
{
    public int TransactionId { get; set; }

    public int ProjectId { get; set; }

    public string? Status { get; set; }

    public string? ConfirmCode { get; set; }

    public byte[]? ProofImage { get; set; }

    public DateTime? CompletedAt { get; set; }

    public virtual ICollection<Feedback> Feedbacks { get; set; } = new List<Feedback>();

    public virtual Project Project { get; set; } = null!;
}
