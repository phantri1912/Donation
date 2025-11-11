using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace Donation.Data.Models;

public class Transaction
{
    [Key]
    public int TransactionId { get; set; }

    public int ProjectId { get; set; }

    public int TransactionStatusId { get; set; }

    public string? ConfirmCode { get; set; }

    public DateTime? CompletedAt { get; set; }

    public DateTime CreatedAt { get; set; }

    public ICollection<Feedback> Feedbacks { get; set; } = new List<Feedback>();

    public Project? Project { get; set; } = null!;

    public ICollection<TransactionProof> TransactionProofs { get; set; } = new List<TransactionProof>();

    public TransactionStatus TransactionStatus { get; set; } = null!;
}
