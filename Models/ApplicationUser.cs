using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace DoctorApp.Models
{
    public class ApplicationUser : IdentityUser
    {
        [Required]
        [MaxLength(80)]
        [Display(Name = "Прізвище")]
        public string LastName { get; set; } = string.Empty;

        [Required]
        [MaxLength(80)]
        [Display(Name = "Ім'я")]
        public string FirstName { get; set; } = string.Empty;

        [MaxLength(80)]
        [Display(Name = "По батькові")]
        public string? MiddleName { get; set; }

        [DataType(DataType.Date)]
        [Display(Name = "Дата народження")]
        public DateTime? BirthDate { get; set; }

        [MaxLength(250)]
        [Display(Name = "Адреса")]
        public string? Address { get; set; }

        public string GetFullName()
        {
            return string.Join(" ", new[] { LastName, FirstName, MiddleName }
                .Where(part => !string.IsNullOrWhiteSpace(part)));
        }
    }
}
