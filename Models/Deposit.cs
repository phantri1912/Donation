using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;

namespace Donation.Models;
[Table("Deposit")]
public partial class Deposit
{
    public int DepositId { get; set; }
    public int UserId { get; set; }
    public decimal Amount { get; set; }
    public DateTime? CreatedAt { get; set; }
    public virtual User User { get; set; } = null!;

    public string? PayPalTransactionId { get; set; }
}
