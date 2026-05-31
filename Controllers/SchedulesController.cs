using System.Security.Claims;
using DoctorApp.Data;
using DoctorApp.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace DoctorApp.Controllers
{
    public class SchedulesController : Controller
    {
        private const int SlotMinutes = 30;
        private readonly ApplicationDbContext _context;

        public SchedulesController(ApplicationDbContext context)
        {
            _context = context;
        }

        [Authorize(Roles = UserRoles.Administrator)]
        public async Task<IActionResult> Index(int? serviceCategoryId, int? doctorId, DateTime? date, string? status)
        {
            var hasFilter = serviceCategoryId.HasValue || doctorId.HasValue || date.HasValue || !string.IsNullOrWhiteSpace(status);
            var selectedDate = date ?? (hasFilter ? DateTime.Today : null);

            var slots = _context.Schedules
                .Include(s => s.Doctor)
                .ThenInclude(d => d!.ServiceCategory)
                .Include(s => s.Appointment)
                .ThenInclude(a => a!.Patient)
                .Include(s => s.Appointment)
                .ThenInclude(a => a!.MedicalService)
                .AsQueryable();

            if (!hasFilter)
            {
                slots = slots.Where(s => false);
            }
            else
            {
                if (serviceCategoryId.HasValue)
                {
                    slots = slots.Where(s => s.Doctor!.ServiceCategoryId == serviceCategoryId.Value);
                }

                if (doctorId.HasValue)
                {
                    slots = slots.Where(s => s.DoctorId == doctorId.Value);
                }

                if (selectedDate.HasValue)
                {
                    slots = slots.Where(s => s.Date.Date == selectedDate.Value.Date);
                }

                if (status == "available")
                {
                    slots = slots.Where(s => s.IsAvailable && s.Appointment == null);
                }
                else if (status == "booked")
                {
                    slots = slots.Where(s => s.Appointment != null);
                }
                else if (status == "canceled")
                {
                    slots = slots.Where(s => s.Appointment != null && s.Appointment.Status == "Скасовано");
                }
                else if (status == "completed")
                {
                    slots = slots.Where(s => s.Appointment != null);
                }
            }

            LoadServiceCategories(serviceCategoryId);
            LoadDoctors(doctorId, serviceCategoryId);
            ViewData["AllDoctors"] = await _context.Doctors
                .OrderBy(d => d.FullName)
                .ToListAsync();
            ViewData["Date"] = selectedDate?.ToString("yyyy-MM-dd");
            ViewData["Status"] = status;
            ViewData["HasFilter"] = hasFilter;
            ViewData["ServiceCategoryIdValue"] = serviceCategoryId;
            ViewData["DoctorIdValue"] = doctorId;
            ViewData["SelectedCategoryName"] = serviceCategoryId.HasValue
                ? await _context.ServiceCategories
                    .Where(c => c.Id == serviceCategoryId.Value)
                    .Select(c => c.Name)
                    .FirstOrDefaultAsync()
                : "Усі напрями";

            var slotList = await slots
                .OrderBy(s => s.StartTime)
                .ThenBy(s => s.Doctor!.FullName)
                .ToListAsync();

            if (status == "booked")
            {
                slotList = slotList
                    .Where(s => s.Appointment != null && !s.Appointment.IsCanceled() && !s.Appointment.IsCompleted())
                    .ToList();
            }
            else if (status == "completed")
            {
                slotList = slotList
                    .Where(s => s.Appointment != null && s.Appointment.IsCompleted())
                    .ToList();
            }

            return View(slotList);
        }

        [Authorize(Roles = UserRoles.Administrator)]
        public async Task<IActionResult> AdminBook(int scheduleId)
        {
            var schedule = await GetAvailableSchedule(scheduleId);
            if (schedule == null)
            {
                return NotFound();
            }

            LoadPatientSuggestions();
            await LoadMedicalServices(schedule.Doctor!.ServiceCategoryId);
            return View(new AdminAppointmentViewModel
            {
                ScheduleId = schedule.Id,
                Schedule = schedule
            });
        }

        [HttpPost]
        [Authorize(Roles = UserRoles.Administrator)]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AdminBook(AdminAppointmentViewModel model)
        {
            var schedule = await GetAvailableSchedule(model.ScheduleId);
            if (schedule == null)
            {
                return NotFound();
            }

            model.Schedule = schedule;
            await LoadMedicalServices(schedule.Doctor!.ServiceCategoryId, model.MedicalServiceId);

            if (await GetValidServiceId(schedule.Doctor.ServiceCategoryId, model.MedicalServiceId) == null)
            {
                ModelState.AddModelError(nameof(model.MedicalServiceId), "Оберіть послугу з напряму лікаря.");
            }

            var service = await GetValidServiceAsync(schedule.Doctor.ServiceCategoryId, model.MedicalServiceId);
            var bookingSlots = service == null
                ? new List<Schedule>()
                : await GetBookingSlotsAsync(schedule, service);

            if (service != null && !bookingSlots.Any())
            {
                ModelState.AddModelError(nameof(model.MedicalServiceId), "Для цієї послуги недостатньо вільного часу підряд.");
            }

            if (!ModelState.IsValid)
            {
                LoadPatientSuggestions();
                return View(model);
            }

            var existingPatient = !string.IsNullOrWhiteSpace(model.ExistingPatientId)
                ? await _context.Users.FirstOrDefaultAsync(u => u.Id == model.ExistingPatientId)
                : null;

            var appointment = existingPatient != null
                ? new Appointment
                {
                    PatientId = existingPatient.Id,
                    DoctorId = schedule.DoctorId,
                    ScheduleId = schedule.Id,
                    MedicalServiceId = model.MedicalServiceId,
                    AppointmentDate = schedule.Date,
                    Status = "Заплановано",
                    Comment = model.Comment,
                    CreatedAt = DateTime.Now
                }
                : new Appointment
                {
                    PatientId = null,
                    GuestLastName = model.LastName,
                    GuestFirstName = model.FirstName,
                    GuestMiddleName = model.MiddleName,
                    GuestPhoneNumber = model.PhoneNumber,
                    GuestEmail = model.Email,
                    DoctorId = schedule.DoctorId,
                    ScheduleId = schedule.Id,
                    MedicalServiceId = model.MedicalServiceId,
                    AppointmentDate = schedule.Date,
                    Status = "Заплановано",
                    Comment = model.Comment,
                    CreatedAt = DateTime.Now
                };

            foreach (var slot in bookingSlots)
            {
                slot.IsAvailable = false;
            }

            _context.Appointments.Add(appointment);
            await _context.SaveChangesAsync();

            TempData["Message"] = "Пацієнта записано на прийом.";
            return RedirectToAction(nameof(Index), new
            {
                serviceCategoryId = schedule.Doctor?.ServiceCategoryId,
                doctorId = schedule.DoctorId,
                date = schedule.Date.ToString("yyyy-MM-dd")
            });
        }

        [Authorize(Roles = UserRoles.Doctor)]
        public async Task<IActionResult> MySchedule(DateTime? date, string? view)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var doctor = await _context.Doctors.FirstOrDefaultAsync(d => d.UserId == userId);

            if (doctor == null)
            {
                return View(new List<Schedule>());
            }

            var selectedDate = (date ?? DateTime.Today).Date;
            var viewMode = view == "day" ? "day" : "week";
            var weekStart = selectedDate.AddDays(-(((int)selectedDate.DayOfWeek + 6) % 7));
            var rangeStart = viewMode == "day" ? selectedDate : weekStart;
            var rangeEnd = viewMode == "day" ? selectedDate : weekStart.AddDays(6);

            var slots = _context.Schedules
                .Include(s => s.Appointment)
                .ThenInclude(a => a!.Patient)
                .Include(s => s.Appointment)
                .ThenInclude(a => a!.MedicalService)
                .Where(s => s.DoctorId == doctor.Id)
                .Where(s => s.Date.Date >= rangeStart && s.Date.Date <= rangeEnd)
                .OrderBy(s => s.Date)
                .ThenBy(s => s.StartTime);

            ViewData["DoctorName"] = doctor.FullName;
            ViewData["ViewMode"] = viewMode;
            ViewData["SelectedDate"] = selectedDate;
            ViewData["RangeStart"] = rangeStart;
            ViewData["RangeEnd"] = rangeEnd;
            return View(await slots.ToListAsync());
        }

        [Authorize(Roles = UserRoles.Administrator)]
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var workSchedule = await _context.WorkSchedules
                .Include(w => w.Doctor)
                .ThenInclude(d => d!.ServiceCategory)
                .Include(w => w.Slots.OrderBy(s => s.StartTime))
                .ThenInclude(s => s.Appointment)
                .ThenInclude(a => a!.Patient)
                .Include(w => w.Slots)
                .ThenInclude(s => s.Appointment)
                .ThenInclude(a => a!.MedicalService)
                .FirstOrDefaultAsync(w => w.Id == id);

            if (workSchedule == null)
            {
                return NotFound();
            }

            return View(workSchedule);
        }

        [Authorize(Roles = UserRoles.Administrator)]
        public async Task<IActionResult> Create(int? doctorId)
        {
            LoadDoctors(doctorId);
            if (doctorId.HasValue)
            {
                var doctorName = await _context.Doctors
                    .Where(d => d.Id == doctorId.Value)
                    .Select(d => d.FullName)
                    .FirstOrDefaultAsync();

                ViewData["SelectedDoctorName"] = doctorName;
            }

            return View(new ScheduleCreateViewModel
            {
                DoctorId = doctorId ?? 0,
                StartDate = DateTime.Today,
                EndDate = DateTime.Today,
                Monday = true,
                Tuesday = true,
                Wednesday = true,
                Thursday = true,
                Friday = true
            });
        }

        [HttpPost]
        [Authorize(Roles = UserRoles.Administrator)]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(ScheduleCreateViewModel model)
        {
            if (ModelState.IsValid)
            {
                var createdSlots = 0;
                var createdDays = 0;

                for (var date = model.StartDate.Date; date <= model.EndDate.Date; date = date.AddDays(1))
                {
                    if (!model.IncludesDay(date))
                    {
                        continue;
                    }

                    var existingSlots = await _context.Schedules
                        .Where(s => s.DoctorId == model.DoctorId && s.Date.Date == date)
                        .ToListAsync();

                    var hasOverlap = existingSlots.Any(s => s.StartTime < model.EndTime && s.EndTime > model.StartTime);
                    if (hasOverlap)
                    {
                        ModelState.AddModelError(string.Empty, $"{date:dd.MM.yyyy}: вказаний проміжок перетинається з уже створеним графіком лікаря.");
                        break;
                    }

                    var workSchedule = new WorkSchedule
                    {
                        DoctorId = model.DoctorId,
                        Date = date,
                        StartTime = model.StartTime,
                        EndTime = model.EndTime
                    };

                    for (var start = model.StartTime; start < model.EndTime; start = start.Add(TimeSpan.FromMinutes(SlotMinutes)))
                    {
                        workSchedule.Slots.Add(new Schedule
                        {
                            DoctorId = model.DoctorId,
                            Date = date,
                            StartTime = start,
                            EndTime = start.Add(TimeSpan.FromMinutes(SlotMinutes)),
                            IsAvailable = true
                        });
                    }

                    _context.WorkSchedules.Add(workSchedule);
                    createdDays++;
                    createdSlots += workSchedule.Slots.Count;
                }

                if (ModelState.IsValid)
                {
                    if (createdDays == 0)
                    {
                        ModelState.AddModelError(string.Empty, "За вибраними датами та днями тижня не знайдено жодного робочого дня.");
                    }
                    else
                    {
                        await _context.SaveChangesAsync();
                        TempData["Message"] = $"Створено робочих днів: {createdDays}. Створено слотів для запису: {createdSlots}.";
                        return RedirectToAction(nameof(Index));
                    }
                }
            }

            LoadDoctors(model.DoctorId);
            ViewData["SelectedDoctorName"] = await _context.Doctors
                .Where(d => d.Id == model.DoctorId)
                .Select(d => d.FullName)
                .FirstOrDefaultAsync();
            return View(model);
        }

        [Authorize(Roles = UserRoles.Administrator)]
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var workSchedule = await _context.WorkSchedules
                .Include(w => w.Doctor)
                .Include(w => w.Slots)
                .ThenInclude(s => s.Appointment)
                .FirstOrDefaultAsync(w => w.Id == id);

            if (workSchedule == null)
            {
                return NotFound();
            }

            return View(workSchedule);
        }

        [HttpPost, ActionName("Delete")]
        [Authorize(Roles = UserRoles.Administrator)]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var workSchedule = await _context.WorkSchedules
                .Include(w => w.Slots)
                .ThenInclude(s => s.Appointment)
                .FirstOrDefaultAsync(w => w.Id == id);

            if (workSchedule == null)
            {
                return NotFound();
            }

            if (workSchedule.Slots.Any(s => s.Appointment != null))
            {
                TempData["Message"] = "Неможливо видалити графік, бо в ньому вже є заброньовані або скасовані прийоми.";
                return RedirectToAction(nameof(Index));
            }

            _context.Schedules.RemoveRange(workSchedule.Slots);
            _context.WorkSchedules.Remove(workSchedule);
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }

        private void LoadServiceCategories(int? selectedId = null)
        {
            ViewData["ServiceCategoryId"] = new SelectList(
                _context.ServiceCategories.OrderBy(c => c.Name),
                "Id",
                "Name",
                selectedId);
        }

        private void LoadDoctors(int? selectedId = null, int? serviceCategoryId = null)
        {
            var doctors = _context.Doctors.AsQueryable();
            if (serviceCategoryId.HasValue)
            {
                doctors = doctors.Where(d => d.ServiceCategoryId == serviceCategoryId.Value);
            }

            ViewData["DoctorId"] = new SelectList(doctors.OrderBy(d => d.FullName), "Id", "FullName", selectedId);
        }

        private void LoadPatientSuggestions()
        {
            var patientRoleId = _context.Roles
                .Where(r => r.Name == UserRoles.Patient)
                .Select(r => r.Id)
                .FirstOrDefault();

            var patients = new List<ApplicationUser>();
            if (patientRoleId != null)
            {
                var patientIds = _context.UserRoles
                    .Where(ur => ur.RoleId == patientRoleId)
                    .Select(ur => ur.UserId);

                patients = _context.Users
                    .Where(u => patientIds.Contains(u.Id))
                    .OrderBy(u => u.LastName)
                    .ThenBy(u => u.FirstName)
                    .ToList();
            }

            ViewData["Patients"] = patients;
        }

        private async Task<Schedule?> GetAvailableSchedule(int scheduleId)
        {
            var currentTime = DateTime.Now.TimeOfDay;

            return await _context.Schedules
                .Include(s => s.Doctor)
                .ThenInclude(d => d!.ServiceCategory)
                .Include(s => s.Appointment)
                .FirstOrDefaultAsync(s =>
                    s.Id == scheduleId &&
                    s.Date.Date >= DateTime.Today &&
                    (s.Date.Date > DateTime.Today || s.StartTime > currentTime) &&
                    s.IsAvailable &&
                    s.Appointment == null);
        }

        private async Task<MedicalService?> GetValidServiceAsync(int categoryId, int? medicalServiceId)
        {
            if (!medicalServiceId.HasValue)
            {
                return null;
            }

            return await _context.MedicalServices.FirstOrDefaultAsync(s =>
                s.Id == medicalServiceId.Value &&
                s.ServiceCategoryId == categoryId &&
                s.IsActive);
        }

        private async Task<List<Schedule>> GetBookingSlotsAsync(Schedule schedule, MedicalService service)
        {
            var requiredSlots = Math.Max(1, (int)Math.Ceiling(service.DurationMinutes / 30.0));
            var endTime = schedule.StartTime.Add(TimeSpan.FromMinutes(requiredSlots * 30));
            var slots = await _context.Schedules
                .Include(s => s.Appointment)
                .Where(s =>
                    s.DoctorId == schedule.DoctorId &&
                    s.Date.Date == schedule.Date.Date &&
                    s.StartTime >= schedule.StartTime &&
                    s.StartTime < endTime)
                .OrderBy(s => s.StartTime)
                .ToListAsync();

            if (slots.Count != requiredSlots)
            {
                return new List<Schedule>();
            }

            for (var i = 0; i < requiredSlots; i++)
            {
                var expectedStart = schedule.StartTime.Add(TimeSpan.FromMinutes(i * 30));
                if (slots[i].StartTime != expectedStart || !slots[i].IsAvailable || slots[i].Appointment != null)
                {
                    return new List<Schedule>();
                }
            }

            return slots;
        }

        private async Task<int?> GetValidServiceId(int categoryId, int? medicalServiceId)
        {
            if (!medicalServiceId.HasValue)
            {
                return null;
            }

            var exists = await _context.MedicalServices.AnyAsync(s =>
                s.Id == medicalServiceId.Value &&
                s.ServiceCategoryId == categoryId &&
                s.IsActive);

            return exists ? medicalServiceId.Value : null;
        }

        private async Task LoadMedicalServices(int categoryId, int? selectedId = null)
        {
            var services = await _context.MedicalServices
                .Where(s => s.ServiceCategoryId == categoryId && s.IsActive)
                .OrderBy(s => s.Name)
                .ToListAsync();

            ViewData["MedicalServices"] = new SelectList(services, "Id", "Name", selectedId);
        }
    }
}
