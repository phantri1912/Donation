using System;
using System.Collections.Generic;

namespace Donation.Data.Models;

public partial class DonationMoney
{
    public int DonationId { get; set; }

    public int ProjectId { get; set; }

    public int UserId { get; set; }

    public decimal Amount { get; set; }

    public DateTime? CreatedAt { get; set; }

    public virtual Project Project { get; set; } = null!;

    public virtual User User { get; set; } = null!;
}
