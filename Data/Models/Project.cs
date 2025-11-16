using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace Donation.Data.Models;

public class Project
{
    [Key]
    public int ProjectId { get; set; }
    public int? UserId { get; set; }
    public int ProjectTypeId { get; set; }
    public string ProjectName { get; set; } = null!;
    public string? Description { get; set; }
    public decimal? Fund { get; set; }
    public byte[]? Image { get; set; }
    public DateTime? StartTime { get; set; }
    public DateTime? EndTime { get; set; }
    public int? OrganizationId { get; set; }
    public string? Address { get; set; }
    public int ProjectStatusId { get; set; }
    public DateTime CreatedAt { get; set; }
    public decimal TotalDonated { get; set; }
    public ICollection<Donation> Donations { get; set; } = new List<Donation>();
    public ICollection<DonationMoney> DonationMoneys { get; set; } = new List<DonationMoney>();
    public UserAccount? User { get; set; }
    public Organization? Organization { get; set; }
    public ProjectStatus ProjectStatus { get; set; } = null!;
    public ProjectType ProjectType { get; set; } = null!;
    public ICollection<Transaction> Transactions { get; set; } = new List<Transaction>();
    public virtual ICollection<Payout> Payouts { get; set; } = new List<Payout>();

}
