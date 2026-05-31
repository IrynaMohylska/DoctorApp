using System.ComponentModel.DataAnnotations;

namespace DoctorApp.Models
{
    public class WorkSchedule
    {
        public int Id { get; set; }

        [Display(Name = "Лікар")]
        public int DoctorId { get; set; }

        [Display(Name = "Лікар")]
        public Doctor? Doctor { get; set; }

        [DataType(DataType.Date)]
        [Display(Name = "Дата")]
        public DateTime Date { get; set; }

        [DataType(DataType.Time)]
        [Display(Name = "Початок роботи")]
        public TimeSpan StartTime { get; set; }

        [DataType(DataType.Time)]
        [Display(Name = "Кінець роботи")]
        public TimeSpan EndTime { get; set; }

        public ICollection<Schedule> Slots { get; set; } = new List<Schedule>();
    }
}
