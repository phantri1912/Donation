using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Drawing.Printing;

namespace Donation.Data.Models;

public class UserAccount
{
    [Key]
    public int UserId { get; set; }

    public string FullName { get; set; } = null!;

    public string Email { get; set; } = null!;

    public string? Phone { get; set; }

    public string PasswordHash { get; set; } = null!;

    public string? Address { get; set; }
    public decimal Wallet { get; set; }

    public DateTime CreatedAt { get; set; }

    public ICollection<Conversation> ConversationUser1s { get; set; } = new List<Conversation>();

    public ICollection<Conversation> ConversationUser2s { get; set; } = new List<Conversation>();

    public ICollection<Donation> Donations { get; set; } = new List<Donation>();

    public ICollection<Feedback> FeedbackFromUsers { get; set; } = new List<Feedback>();

    public ICollection<Feedback> FeedbackToUsers { get; set; } = new List<Feedback>();

    public virtual ICollection<Payout> Payouts { get; set; } = new List<Payout>();

    public ICollection<Message> Messages { get; set; } = new List<Message>();
    public ICollection<Deposit> Deposits { get; set; } = new List<Deposit>();
    public ICollection<DonationMoney> DonationMoneys { get; set; } = new List<DonationMoney>();
    public ICollection<UserRole> UserRoles { get; set; } = new List<UserRole>();
    public ICollection<Project> Projects { get; set; } = new List<Project>();
}
