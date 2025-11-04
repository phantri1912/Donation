using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
using CharityDonation.Data.Models;

public partial class Deposit
{
    public int DepositId { get; set; }
    [ForeignKey(nameof(User))]
    public int UserId { get; set; }


    public decimal Amount { get; set; }
    public DateTime? CreatedAt { get; set; }
    public string? PayPalTransactionId { get; set; }

    public virtual UserAccount? User { get; set; } = null!;
}
