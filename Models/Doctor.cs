using System.ComponentModel.DataAnnotations;

namespace DoctorApp.Models
{
    public class Doctor
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Вкажіть ПІБ лікаря")]
        [MaxLength(150)]
        [Display(Name = "ПІБ лікаря")]
        public string FullName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Вкажіть посаду лікаря")]
        [MaxLength(150)]
        [Display(Name = "Посада лікаря")]
        public string Position { get; set; } = string.Empty;

        [Display(Name = "Медичний напрям")]
        public int ServiceCategoryId { get; set; }

        [Display(Name = "Медичний напрям")]
        public ServiceCategory? ServiceCategory { get; set; }

        [Display(Name = "Досвід роботи")]
        public int Experience { get; set; }

        [MaxLength(1000, ErrorMessage = "Досьє не може містити більше 1000 символів.")]
        [Display(Name = "Досьє")]
        public string? Description { get; set; }

        [MaxLength(300)]
        [Display(Name = "Фото")]
        public string? PhotoUrl { get; set; }

        public string? UserId { get; set; }

        public ICollection<Schedule> Schedules { get; set; } = new List<Schedule>();

        public ICollection<WorkSchedule> WorkSchedules { get; set; } = new List<WorkSchedule>();

        public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();
    }
}
