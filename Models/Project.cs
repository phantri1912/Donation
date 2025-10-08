using System;
using System.Collections.Generic;

namespace Donation.Models;

public partial class Project
{
    public int ProjectId { get; set; }

    public int UserId { get; set; }

    public string? Description { get; set; }

    public string? ProjectType { get; set; }

    public string? ProjectName { get; set; }

    public decimal? Fund { get; set; }

    public byte[]? Image { get; set; }

    public DateTime? StartTime { get; set; }

    public DateTime? EndTime { get; set; }

    public int? OrganizationId { get; set; }

    public string? Address { get; set; }

    public string? Status { get; set; }

    public virtual ICollection<DonationMoney> DonationMoneys { get; set; } = new List<DonationMoney>();

    public virtual Organization Organization { get; set; } = null!;

    public virtual ICollection<Transaction> Transactions { get; set; } = new List<Transaction>();

    public virtual User User { get; set; } = null!;
    // Computed property
    public decimal TotalDonated { get; set; }
}
