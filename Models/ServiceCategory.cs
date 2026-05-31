using System.ComponentModel.DataAnnotations;

namespace DoctorApp.Models
{
    public class ServiceCategory
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Вкажіть назву категорії")]
        [MaxLength(100)]
        [Display(Name = "Назва")]
        public string Name { get; set; } = string.Empty;

        [MaxLength(500)]
        [Display(Name = "Опис")]
        public string? Description { get; set; }

        [Display(Name = "Активна")]
        public bool IsActive { get; set; } = true;

        public ICollection<Doctor> Doctors { get; set; } = new List<Doctor>();

        public ICollection<MedicalService> Services { get; set; } = new List<MedicalService>();
    }
}
