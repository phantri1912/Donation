using System;
using System.Collections.Generic;

namespace CharityDonation.Data.Models;

public partial class OrganizationBankAccount
{
    public int OrgBankAccountId { get; set; }

    public int OrganizationId { get; set; }

    public string? BankName { get; set; }

    public string AccountNumber { get; set; } = null!;

    public string? AccountHolder { get; set; }

    public virtual Organization Organization { get; set; } = null!;
}
