using System.ComponentModel.DataAnnotations;

namespace DoctorApp.Models
{
    public class MedicalService
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Вкажіть назву послуги")]
        [MaxLength(150)]
        [Display(Name = "Назва")]
        public string Name { get; set; } = string.Empty;

        [MaxLength(700)]
        [Display(Name = "Опис")]
        public string? Description { get; set; }

        [Display(Name = "Ціна")]
        public decimal Price { get; set; }

        [Display(Name = "Тривалість, хв")]
        public int DurationMinutes { get; set; } = 30;

        [Display(Name = "Категорія послуг")]
        public int ServiceCategoryId { get; set; }

        [Display(Name = "Категорія послуг")]
        public ServiceCategory? ServiceCategory { get; set; }

        [Display(Name = "Активна")]
        public bool IsActive { get; set; } = true;

        public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();
    }
}
