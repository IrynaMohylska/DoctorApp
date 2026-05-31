using System.ComponentModel.DataAnnotations;

namespace DoctorApp.Models
{
    public class AppointmentFile
    {
        public int Id { get; set; }

        [Display(Name = "Запис")]
        public int AppointmentId { get; set; }

        [Display(Name = "Запис")]
        public Appointment? Appointment { get; set; }

        [Required]
        [MaxLength(200)]
        [Display(Name = "Назва файлу")]
        public string FileName { get; set; } = string.Empty;

        [Required]
        [MaxLength(300)]
        [Display(Name = "Шлях до файлу")]
        public string FilePath { get; set; } = string.Empty;

        [MaxLength(100)]
        [Display(Name = "Тип файлу")]
        public string? ContentType { get; set; }

        [Display(Name = "Дата завантаження")]
        public DateTime UploadedAt { get; set; } = DateTime.Now;
    }
}
