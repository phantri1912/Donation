using System.ComponentModel.DataAnnotations;

namespace Donation.Models.ViewModels
{
    public class WithdrawViewModel
    {
        [Required, Range(1, double.MaxValue, ErrorMessage = "Số tiền phải lớn hơn 0.")]
        public decimal Amount { get; set; }

        [Required, EmailAddress]
        public string PayPalEmail { get; set; } = string.Empty;
    }
}
