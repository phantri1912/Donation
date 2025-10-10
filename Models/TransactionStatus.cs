using System;
using System.Collections.Generic;

namespace Donation.Models;

public partial class TransactionStatus
{
    public int TransactionStatusId { get; set; }

    public string StatusName { get; set; } = null!;

    public virtual ICollection<Transaction> Transactions { get; set; } = new List<Transaction>();
}
