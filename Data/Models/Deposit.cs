using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
using System.ComponentModel.DataAnnotations;

namespace CharityDonation.Data.Models;

public partial class Deposit
{
    public int DepositId { get; set; }
    public int UserId { get; set; }
    public decimal Amount { get; set; }
    public DateTime? CreatedAt { get; set; }
    public virtual UserAccount UserAccount { get; set; } = null!;
    public string? PayPalTransactionId { get; set; }
}
