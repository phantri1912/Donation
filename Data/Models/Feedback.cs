using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Donation.Data.Models;

public class Feedback
{
    [Key]
    public int FeedbackId { get; set; }
    public int FromUserId { get; set; }
    public int ToUserId { get; set; }
    public int TransactionId { get; set; }
    public int Rating { get; set; }
    public string Comment { get; set; } = null!;
    public DateTime CreatedAt { get; set; }

    [ForeignKey(nameof(FromUserId))]
    public UserAccount FromUser { get; set; } = null!;

    [ForeignKey(nameof(ToUserId))]
    public UserAccount ToUser { get; set; } = null!;

    [ForeignKey(nameof(TransactionId))]
    public Transaction Transaction { get; set; } = null!;
}
