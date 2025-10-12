namespace CharityDonation.ViewModels
{
    public class OrgBankAccountVM
    {
        public int OrgBankAccountId { get; set; }

        public int OrganizationId { get; set; }

        public string? BankName { get; set; }

        public string AccountNumber { get; set; } = null!;

        public string? AccountHolder { get; set; }
    }
}
