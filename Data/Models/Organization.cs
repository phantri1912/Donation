using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace Donation.Data.Models;

public partial class Organization
{
    [Key]
    public int OrganizationId { get; set; }

    public string Name { get; set; } = null!;

    public string? Address { get; set; }

    public string? Phone { get; set; }

    public string? Email { get; set; }

    public byte[]? Logo { get; set; }

    public DateTime CreatedAt { get; set; }

    public ICollection<OrganizationBankAccount> OrganizationBankAccounts { get; set; } = new List<OrganizationBankAccount>();

    public ICollection<Project> Projects { get; set; } = new List<Project>();
}
