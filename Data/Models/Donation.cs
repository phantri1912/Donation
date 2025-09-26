using System;
using System.Collections.Generic;

namespace CharityDonation.Data.Models;

public partial class Donation
{
    public int DonationId { get; set; }

    public int ProjectId { get; set; }

    public int? UserId { get; set; }

    public int? GuestId { get; set; }

    public decimal Amount { get; set; }

    public DateTime CreatedAt { get; set; }

    public virtual Guest? Guest { get; set; }

    public virtual Project Project { get; set; } = null!;

    public virtual UserAccount? User { get; set; }
}
