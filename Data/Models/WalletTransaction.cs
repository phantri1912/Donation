using System;
using System.Collections.Generic;

namespace CharityDonation.Data.Models;

public partial class WalletTransaction
{
    public int WalletTransactionId { get; set; }

    public int UserId { get; set; }

    public decimal Amount { get; set; }

    public string TransactionType { get; set; } = null!;

    public string? ReferenceId { get; set; }

    public DateTime CreatedAt { get; set; }

    public virtual UserAccount User { get; set; } = null!;
}
