using System.ComponentModel.DataAnnotations;

namespace DoctorApp.Models
{
    public class SiteContent
    {
        public int Id { get; set; }

        [Required]
        [MaxLength(100)]
        public string Key { get; set; } = string.Empty;

        [Required]
        [MaxLength(150)]
        [Display(Name = "Назва")]
        public string Label { get; set; } = string.Empty;

        [Required(ErrorMessage = "Вкажіть текст")]
        [MaxLength(1000)]
        [Display(Name = "Текст")]
        public string Text { get; set; } = string.Empty;

        public int SortOrder { get; set; }
    }
}
