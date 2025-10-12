using CharityDonation.Data.Models;

namespace CharityDonation.ViewModels
{
    public class TransactionVM
    {
        public int TransactionId { get; set; }

        public int ProjectId { get; set; }

        public int TransactionStatusId { get; set; }

        public string? ConfirmCode { get; set; }

        public DateTime? CompletedAt { get; set; }

        public DateTime CreatedAt { get; set; }

        public Project? Project { get; set; }

        public TransactionStatus? TransactionStatus { get; set; }
    }
}
