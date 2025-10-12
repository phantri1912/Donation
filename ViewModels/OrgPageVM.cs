namespace CharityDonation.ViewModels
{
    public class OrgPageVM
    {
        public OrganizationVM? newOrg { get; set; }
        public IEnumerable<OrganizationVM>? OrgList { get; set; }
    }
}
