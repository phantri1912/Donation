using System;
using System.Collections.Generic;

namespace Donation.Data.Models;

public class Guest
{
    public int GuestId { get; set; }

    public string FullName { get; set; } = null!;

    public string Email { get; set; } = null!;

    public DateTime CreatedAt { get; set; }

    public ICollection<Donation> Donations { get; set; } = new List<Donation>();
}
