using System.ComponentModel.DataAnnotations;

namespace DoctorApp.Models
{
    public class ProfileEditViewModel
    {
        [Required(ErrorMessage = "Вкажіть прізвище")]
        [MaxLength(80)]
        [Display(Name = "Прізвище")]
        public string LastName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Вкажіть ім'я")]
        [MaxLength(80)]
        [Display(Name = "Ім'я")]
        public string FirstName { get; set; } = string.Empty;

        [MaxLength(80)]
        [Display(Name = "По батькові")]
        public string? MiddleName { get; set; }

        [RegularExpression(@"^\+380\s\(\d{2}\)\s\d{3}-\d{2}-\d{2}$", ErrorMessage = "Вкажіть номер у форматі +380 (XX) XXX-XX-XX")]
        [Display(Name = "Телефон")]
        public string? PhoneNumber { get; set; }

        [DataType(DataType.Date)]
        [Display(Name = "Дата народження")]
        public DateTime? BirthDate { get; set; }

        [MaxLength(250)]
        [Display(Name = "Адреса")]
        public string? Address { get; set; }
    }
}
