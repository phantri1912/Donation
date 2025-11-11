using Microsoft.CodeAnalysis;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Donation.Data.Models;

public class DonationMoney
{
    [Key]
    public int DonationId { get; set; }
    public string? PayPalTransactionId { get; set; }

    public int ProjectId { get; set; }

    public int UserId { get; set; }

    public decimal Amount { get; set; }

    public DateTime CreatedAt { get; set; }

    [ForeignKey(nameof(ProjectId))]
    public Project Project { get; set; } = null!;

    [ForeignKey(nameof(UserId))]
    public UserAccount? User { get; set; } = null!;
}
