namespace Donation.ViewModels
{
using System.ComponentModel.DataAnnotations;

namespace CharityDonation.ViewModels
{
    public class LoginViewModel
    {
        [Required(ErrorMessage = "Vui lòng nhập email.")]
        [EmailAddress(ErrorMessage = "Email không hợp lệ.")]
        [Display(Name = "Email")]
        [Required(ErrorMessage = "Email là bắt buộc.")]
        [EmailAddress]
        public string Email { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập mật khẩu.")]
        [Required(ErrorMessage = "Mật khẩu là bắt buộc.")]
        [DataType(DataType.Password)]
        [Display(Name = "Mật khẩu")]
        public string Password { get; set; }

        // Dùng để redirect sau khi login (nếu có)
        public string ReturnUrl { get; set; }= "Index";
        [Display(Name = "Ghi nhớ tôi")]
        public bool RememberMe { get; set; }
    }
}
