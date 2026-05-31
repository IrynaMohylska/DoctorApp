using System.ComponentModel.DataAnnotations;

namespace DoctorApp.Models
{
    public class Schedule
    {
        public int Id { get; set; }

        [Display(Name = "Лікар")]
        public int DoctorId { get; set; }

        [Display(Name = "Лікар")]
        public Doctor? Doctor { get; set; }

        [Display(Name = "Графік роботи")]
        public int? WorkScheduleId { get; set; }

        [Display(Name = "Графік роботи")]
        public WorkSchedule? WorkSchedule { get; set; }

        [DataType(DataType.Date)]
        [Display(Name = "Дата")]
        public DateTime Date { get; set; }

        [DataType(DataType.Time)]
        [Display(Name = "Початок")]
        public TimeSpan StartTime { get; set; }

        [DataType(DataType.Time)]
        [Display(Name = "Кінець")]
        public TimeSpan EndTime { get; set; }

        [Display(Name = "Доступний")]
        public bool IsAvailable { get; set; } = true;

        public Appointment? Appointment { get; set; }
    }
}
