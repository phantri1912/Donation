namespace CharityDonation.ViewModels
{
    public class OrganizationVM
    {
        public int OrganizationId { get; set; }
        public string? Name { get; set; }
        public string? Address { get; set; }
        public string? Phone { get; set; }
        public string? Email { get; set; }
        public byte[]? Logo { get; set; }
        public DateTime CreateAt { get; set; } = DateTime.Now;
        }
}
