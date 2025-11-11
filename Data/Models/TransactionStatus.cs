using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace Donation.Data.Models;

public class TransactionStatus
{
    [Key]
    public int TransactionStatusId { get; set; }

    public string StatusName { get; set; } = null!;

    public ICollection<Transaction> Transactions { get; set; } = new List<Transaction>();
}
