using System;
using System.Collections.Generic;

namespace Donation.Data.Models;

public partial class Organization
{
    public int OrganizationId { get; set; }

    public string? Name { get; set; }

    public string? Address { get; set; }

    public string? Phone { get; set; }

    public string? Email { get; set; }

    public byte[]? Logo { get; set; }

    public string? BankAccount { get; set; }

    public virtual ICollection<Project> Projects { get; set; } = new List<Project>();
}
