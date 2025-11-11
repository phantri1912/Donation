using Donation.Data.Models;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

public class Deposit
{
    [Key]
    public int DepositId { get; set; }
    public int UserId { get; set; }
    public decimal Amount { get; set; }
    public string PayPalTransactionId { get; set; } = null!;
    public DateTime CreatedAt { get; set; }

    [ForeignKey(nameof(UserId))]
    public UserAccount User { get; set; } = null!;
}
