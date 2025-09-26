using System;
using System.Collections.Generic;

namespace CharityDonation.Data.Models;

public partial class Transaction
{
    public int TransactionId { get; set; }

    public int ProjectId { get; set; }

    public int TransactionStatusId { get; set; }

    public string? ConfirmCode { get; set; }

    public DateTime? CompletedAt { get; set; }

    public DateTime CreatedAt { get; set; }

    public virtual ICollection<Feedback> Feedbacks { get; set; } = new List<Feedback>();

    public virtual Project Project { get; set; } = null!;

    public virtual ICollection<TransactionProof> TransactionProofs { get; set; } = new List<TransactionProof>();

    public virtual TransactionStatus TransactionStatus { get; set; } = null!;
}
