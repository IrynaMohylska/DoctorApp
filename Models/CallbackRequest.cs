using System.ComponentModel.DataAnnotations;

namespace DoctorApp.Models
{
    public class CallbackRequest
    {
        public int Id { get; set; }

        [Required]
        [RegularExpression(@"^\+380\s\(\d{2}\)\s\d{3}-\d{2}-\d{2}$", ErrorMessage = "Вкажіть номер у форматі +380 (XX) XXX-XX-XX")]
        [MaxLength(30)]
        [Display(Name = "Номер телефону")]
        public string PhoneNumber { get; set; } = string.Empty;

        [MaxLength(150)]
        [Display(Name = "Ім'я")]
        public string? Name { get; set; }

        [Display(Name = "Створено")]
        public DateTime CreatedAt { get; set; } = DateTime.Now;

        [Display(Name = "Опрацьовано")]
        public bool IsProcessed { get; set; }
    }
}
