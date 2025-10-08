using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace Donation.Models;

public partial class User
{
    [Key]
    public int UserId { get; set; }

    public string FullName { get; set; } = null!;

    public string? Email { get; set; }

    public string? Phone { get; set; }

    public string PasswordHash { get; set; } = null!;

    public string? Address { get; set; }

    public decimal? Wallet { get; set; }

    public DateTime? CreateAt { get; set; }

    public string? Role { get; set; }

    public virtual ICollection<DonationMoney> DonationMoneys { get; set; } = new List<DonationMoney>();

    public virtual ICollection<Feedback> FeedbackFromUsers { get; set; } = new List<Feedback>();

    public virtual ICollection<Feedback> FeedbackToUsers { get; set; } = new List<Feedback>();

    public virtual ICollection<Project> Projects { get; set; } = new List<Project>();

    
}
