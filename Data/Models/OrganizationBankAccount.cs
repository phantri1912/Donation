using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace Donation.Data.Models;

public partial class OrganizationBankAccount
{
    [Key]
    public int OrgBankAccountId { get; set; }

    public int OrganizationId { get; set; }

    public string? BankName { get; set; }

    public string AccountNumber { get; set; } = null!;

    public string? AccountHolder { get; set; }

    public Organization Organization { get; set; } = null!;
}
