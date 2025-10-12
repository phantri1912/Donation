namespace CharityDonation.ViewModels
{
    public class UserAccountVM
    {
        public int UserId { get; set; }
        public string FullName { get; set; } = null!;
        public string Email { get; set; } = null!;
        public string? Phone { get; set; }
        public string PasswordHash { get; set; } = null!;
        public string? Address { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}
