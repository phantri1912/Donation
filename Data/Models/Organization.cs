using System;
using System.Collections.Generic;

namespace CharityDonation.Data.Models;

public partial class Organization
{
    public int OrganizationId { get; set; }

    public string Name { get; set; } = null!;

    public string? Address { get; set; }

    public string? Phone { get; set; }

    public string? Email { get; set; }

    public byte[]? Logo { get; set; }

    public DateTime CreatedAt { get; set; }

    public virtual ICollection<OrganizationBankAccount> OrganizationBankAccounts { get; set; } = new List<OrganizationBankAccount>();

    public virtual ICollection<Project> Projects { get; set; } = new List<Project>();
}
