using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace CharityDonation.Data.Models;

public partial class UserAccount
{
    [Key]
    public int UserId { get; set; }

    public string FullName { get; set; } = null!;

    public string Email { get; set; } = null!;

    public string? Phone { get; set; }

    public string PasswordHash { get; set; } = null!;

    public string? Address { get; set; }

    public DateTime CreatedAt { get; set; }

    public virtual ICollection<Donation> Donations { get; set; } = new List<Donation>();

    public virtual ICollection<Feedback> FeedbackFromUsers { get; set; } = new List<Feedback>();

    public virtual ICollection<Feedback> FeedbackToUsers { get; set; } = new List<Feedback>();

    public virtual ICollection<Project> Projects { get; set; } = new List<Project>();

    
    public virtual ICollection<UserRole> UserRoles { get; set; } = new List<UserRole>();

    public virtual ICollection<WalletTransaction> WalletTransactions { get; set; } = new List<WalletTransaction>();
}
