using System.ComponentModel.DataAnnotations;

namespace CharityDonation.ViewModels
{
    public class AccountVM
    {
        [Required(ErrorMessage = "*")]
        [DataType(DataType.EmailAddress)]
        [EmailAddress(ErrorMessage = "Email không hợp lệ")]
        public string Email { get; set; }

        [Required(ErrorMessage = "*")]
        [DataType(DataType.Password)]
        public string Password { get; set; }

        [Required(ErrorMessage = "*")]
        [MaxLength(50, ErrorMessage = "Tối đa 50 ký tự")]
        public string FullName { get; set; }

        [MaxLength(60, ErrorMessage = "Tối đa 60 ký tự")]
        public string Address { get; set; }

        [MaxLength(24, ErrorMessage = "Tối đa 24 ký tự")]
        [RegularExpression(@"0[9875]\d{8}", ErrorMessage = "Số điện thoại không hợp lệ")]
        public string Phone { get; set; }
    }
}
