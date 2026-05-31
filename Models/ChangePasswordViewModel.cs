using System.ComponentModel.DataAnnotations;

namespace DoctorApp.Models
{
    public class ChangePasswordViewModel
    {
        [Required(ErrorMessage = "Вкажіть поточний пароль")]
        [DataType(DataType.Password)]
        [Display(Name = "Поточний пароль")]
        public string CurrentPassword { get; set; } = string.Empty;

        [Required(ErrorMessage = "Вкажіть новий пароль")]
        [StringLength(100, ErrorMessage = "Пароль повинен містити від {2} до {1} символів.", MinimumLength = 6)]
        [DataType(DataType.Password)]
        [Display(Name = "Новий пароль")]
        public string NewPassword { get; set; } = string.Empty;

        [DataType(DataType.Password)]
        [Display(Name = "Підтвердження нового пароля")]
        [Compare("NewPassword", ErrorMessage = "Пароль і підтвердження пароля не збігаються.")]
        public string ConfirmPassword { get; set; } = string.Empty;
    }
}
