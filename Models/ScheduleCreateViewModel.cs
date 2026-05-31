using System.ComponentModel.DataAnnotations;

namespace DoctorApp.Models
{
    public class ScheduleCreateViewModel : IValidatableObject
    {
        [Display(Name = "Лікар")]
        public int DoctorId { get; set; }

        [DataType(DataType.Date)]
        [Display(Name = "Початкова дата")]
        public DateTime StartDate { get; set; } = DateTime.Today;

        [DataType(DataType.Date)]
        [Display(Name = "Кінцева дата")]
        public DateTime EndDate { get; set; } = DateTime.Today;

        [DataType(DataType.Time)]
        [Display(Name = "Початок роботи")]
        public TimeSpan StartTime { get; set; }

        [DataType(DataType.Time)]
        [Display(Name = "Кінець роботи")]
        public TimeSpan EndTime { get; set; }

        [Display(Name = "Понеділок")]
        public bool Monday { get; set; }

        [Display(Name = "Вівторок")]
        public bool Tuesday { get; set; }

        [Display(Name = "Середа")]
        public bool Wednesday { get; set; }

        [Display(Name = "Четвер")]
        public bool Thursday { get; set; }

        [Display(Name = "П'ятниця")]
        public bool Friday { get; set; }

        [Display(Name = "Субота")]
        public bool Saturday { get; set; }

        [Display(Name = "Неділя")]
        public bool Sunday { get; set; }

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (EndDate.Date < StartDate.Date)
            {
                yield return new ValidationResult("Кінцева дата не може бути раніше початкової.", new[] { nameof(EndDate) });
            }

            if (EndTime <= StartTime)
            {
                yield return new ValidationResult("Кінець роботи повинен бути пізніше початку.", new[] { nameof(EndTime) });
            }

            var durationMinutes = (EndTime - StartTime).TotalMinutes;
            if (durationMinutes > 0 && durationMinutes % 30 != 0)
            {
                yield return new ValidationResult("Робочий проміжок повинен ділитися на слоти по 30 хвилин.", new[] { nameof(EndTime) });
            }

            if (!Monday && !Tuesday && !Wednesday && !Thursday && !Friday && !Saturday && !Sunday)
            {
                yield return new ValidationResult("Оберіть хоча б один день тижня.");
            }
        }

        public bool IncludesDay(DateTime date)
        {
            return date.DayOfWeek switch
            {
                DayOfWeek.Monday => Monday,
                DayOfWeek.Tuesday => Tuesday,
                DayOfWeek.Wednesday => Wednesday,
                DayOfWeek.Thursday => Thursday,
                DayOfWeek.Friday => Friday,
                DayOfWeek.Saturday => Saturday,
                DayOfWeek.Sunday => Sunday,
                _ => false
            };
        }
    }
}
