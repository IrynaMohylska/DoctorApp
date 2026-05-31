using System.ComponentModel.DataAnnotations;

namespace DoctorApp.Models
{
    public class Appointment
    {
        public int Id { get; set; }

        public string? PatientId { get; set; }

        [Display(Name = "Пацієнт")]
        public ApplicationUser? Patient { get; set; }

        [MaxLength(80)]
        [Display(Name = "Прізвище")]
        public string? GuestLastName { get; set; }

        [MaxLength(80)]
        [Display(Name = "Ім'я")]
        public string? GuestFirstName { get; set; }

        [MaxLength(80)]
        [Display(Name = "По батькові")]
        public string? GuestMiddleName { get; set; }

        [MaxLength(30)]
        [Display(Name = "Телефон")]
        public string? GuestPhoneNumber { get; set; }

        [MaxLength(150)]
        [Display(Name = "Email")]
        public string? GuestEmail { get; set; }

        [Display(Name = "Лікар")]
        public int DoctorId { get; set; }

        [Display(Name = "Лікар")]
        public Doctor? Doctor { get; set; }

        [Display(Name = "Слот розкладу")]
        public int ScheduleId { get; set; }

        [Display(Name = "Слот розкладу")]
        public Schedule? Schedule { get; set; }

        [Display(Name = "Послуга")]
        public int? MedicalServiceId { get; set; }

        [Display(Name = "Послуга")]
        public MedicalService? MedicalService { get; set; }

        [Display(Name = "Дата прийому")]
        public DateTime AppointmentDate { get; set; }

        [Required]
        [Display(Name = "Статус")]
        public string Status { get; set; } = "Заплановано";

        [MaxLength(500)]
        [Display(Name = "Коментар")]
        public string? Comment { get; set; }

        [MaxLength(1000)]
        [Display(Name = "Скарги")]
        public string? Complaints { get; set; }

        [MaxLength(1000)]
        [Display(Name = "Нотатки лікаря")]
        public string? DoctorNotes { get; set; }

        [MaxLength(1000)]
        [Display(Name = "Діагноз")]
        public string? Diagnosis { get; set; }

        [MaxLength(1500)]
        [Display(Name = "Призначення")]
        public string? Prescription { get; set; }

        [Display(Name = "Дата створення")]
        public DateTime CreatedAt { get; set; } = DateTime.Now;

        public ICollection<AppointmentFile> Files { get; set; } = new List<AppointmentFile>();

        public string GetPatientName()
        {
            if (Patient != null)
            {
                return Patient.GetFullName();
            }

            var guestName = string.Join(" ", new[] { GuestLastName, GuestFirstName, GuestMiddleName }
                .Where(part => !string.IsNullOrWhiteSpace(part)));

            return string.IsNullOrWhiteSpace(guestName) ? "Гість" : guestName;
        }

        public string GetPatientPhone()
        {
            return PhoneNumberHelper.Format(Patient?.PhoneNumber ?? GuestPhoneNumber);
        }

        public TimeSpan? GetAppointmentEndTime()
        {
            if (Schedule == null)
            {
                return null;
            }

            var duration = MedicalService?.DurationMinutes ?? 30;
            return Schedule.StartTime.Add(TimeSpan.FromMinutes(duration));
        }

        public DateTime? GetAppointmentEndDateTime()
        {
            var endTime = GetAppointmentEndTime();
            if (endTime == null)
            {
                return null;
            }

            return AppointmentDate.Date.Add(endTime.Value);
        }

        public bool IsCanceled()
        {
            return Status == "Скасовано";
        }

        public bool IsCompleted()
        {
            if (Status == "Завершено")
            {
                return true;
            }

            var endDateTime = GetAppointmentEndDateTime();
            return !IsCanceled() && endDateTime.HasValue && endDateTime.Value < DateTime.Now;
        }

        public string GetDisplayStatus()
        {
            if (IsCanceled())
            {
                return "Скасовано";
            }

            return IsCompleted() ? "Завершено" : Status;
        }
    }
}
