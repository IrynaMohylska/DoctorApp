using System.ComponentModel.DataAnnotations;

namespace DoctorApp.Models
{
    public class ChangeEmailViewModel
    {
        [Display(Name = "Поточна електронна пошта")]
        public string? CurrentEmail { get; set; }

        [Required(ErrorMessage = "Вкажіть нову електронну пошту")]
        [EmailAddress(ErrorMessage = "Некоректна електронна пошта")]
        [Display(Name = "Нова електронна пошта")]
        public string NewEmail { get; set; } = string.Empty;

        [Required(ErrorMessage = "Вкажіть поточний пароль")]
        [DataType(DataType.Password)]
        [Display(Name = "Поточний пароль")]
        public string CurrentPassword { get; set; } = string.Empty;
    }
}
