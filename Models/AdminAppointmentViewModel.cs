using System.ComponentModel.DataAnnotations;

namespace DoctorApp.Models
{
    public class AdminAppointmentViewModel
    {
        public int ScheduleId { get; set; }

        public Schedule? Schedule { get; set; }

        public string? ExistingPatientId { get; set; }

        [Required(ErrorMessage = "Оберіть послугу")]
        [Display(Name = "Послуга")]
        public int? MedicalServiceId { get; set; }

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

        [Required(ErrorMessage = "Вкажіть номер телефону")]
        [RegularExpression(@"^\+380\s\(\d{2}\)\s\d{3}-\d{2}-\d{2}$", ErrorMessage = "Вкажіть номер у форматі +380 (XX) XXX-XX-XX")]
        [MaxLength(30)]
        [Display(Name = "Телефон")]
        public string PhoneNumber { get; set; } = string.Empty;

        [EmailAddress(ErrorMessage = "Некоректна електронна пошта")]
        [MaxLength(150)]
        [Display(Name = "Email")]
        public string? Email { get; set; }

        [MaxLength(500)]
        [Display(Name = "Коментар")]
        public string? Comment { get; set; }
    }
}
