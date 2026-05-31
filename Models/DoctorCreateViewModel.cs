using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace DoctorApp.Models
{
    public class DoctorCreateViewModel
    {
        [Required(ErrorMessage = "Вкажіть прізвище лікаря")]
        [MaxLength(80)]
        [Display(Name = "Прізвище")]
        public string LastName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Вкажіть ім'я лікаря")]
        [MaxLength(80)]
        [Display(Name = "Ім'я")]
        public string FirstName { get; set; } = string.Empty;

        [MaxLength(80)]
        [Display(Name = "По батькові")]
        public string? MiddleName { get; set; }

        [Required(ErrorMessage = "Вкажіть посаду лікаря")]
        [MaxLength(150)]
        [Display(Name = "Посада лікаря")]
        public string Position { get; set; } = string.Empty;

        [Display(Name = "Медичний напрям")]
        public int ServiceCategoryId { get; set; }

        [Display(Name = "Досвід роботи")]
        public int Experience { get; set; }

        [MaxLength(1000, ErrorMessage = "Досьє не може містити більше 1000 символів.")]
        [Display(Name = "Досьє")]
        public string? Description { get; set; }

        [MaxLength(300)]
        [Display(Name = "Фото")]
        public string? PhotoUrl { get; set; }

        [Display(Name = "Файл фото")]
        public IFormFile? PhotoFile { get; set; }

        [Required(ErrorMessage = "Вкажіть електронну пошту для входу лікаря")]
        [EmailAddress(ErrorMessage = "Некоректна електронна пошта")]
        [Display(Name = "Email для входу")]
        public string Email { get; set; } = string.Empty;

        [RegularExpression(@"^\+380\s\(\d{2}\)\s\d{3}-\d{2}-\d{2}$", ErrorMessage = "Вкажіть номер у форматі +380 (XX) XXX-XX-XX")]
        [Display(Name = "Телефон")]
        public string? PhoneNumber { get; set; }

        [Required(ErrorMessage = "Вкажіть пароль для лікаря")]
        [StringLength(100, ErrorMessage = "Пароль повинен містити від {2} до {1} символів.", MinimumLength = 6)]
        [DataType(DataType.Password)]
        [Display(Name = "Пароль")]
        public string Password { get; set; } = string.Empty;

        [DataType(DataType.Password)]
        [Display(Name = "Підтвердження пароля")]
        [Compare("Password", ErrorMessage = "Пароль і підтвердження пароля не збігаються.")]
        public string ConfirmPassword { get; set; } = string.Empty;

        public string GetFullName()
        {
            return string.Join(" ", new[] { LastName, FirstName, MiddleName }
                .Where(part => !string.IsNullOrWhiteSpace(part)));
        }
    }
}
