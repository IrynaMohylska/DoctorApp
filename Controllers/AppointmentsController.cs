using System.Security.Claims;
using DoctorApp.Data;
using DoctorApp.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace DoctorApp.Controllers
{
    public class AppointmentsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IWebHostEnvironment _environment;

        public AppointmentsController(ApplicationDbContext context, IWebHostEnvironment environment)
        {
            _context = context;
            _environment = environment;
        }

        [Authorize(Roles = UserRoles.Administrator)]
        public async Task<IActionResult> Index(int? serviceCategoryId, int? doctorId, DateTime? date, string? status)
        {
            var appointments = await _context.Appointments
                .Include(a => a.Doctor)
                .ThenInclude(d => d!.ServiceCategory)
                .Include(a => a.Schedule)
                .Include(a => a.Patient)
                .Include(a => a.MedicalService)
                .ToListAsync();

            if (serviceCategoryId.HasValue)
            {
                appointments = appointments
                    .Where(a => a.Doctor?.ServiceCategoryId == serviceCategoryId.Value)
                    .ToList();
            }

            if (doctorId.HasValue)
            {
                appointments = appointments
                    .Where(a => a.DoctorId == doctorId.Value)
                    .ToList();
            }

            if (date.HasValue)
            {
                appointments = appointments
                    .Where(a => a.AppointmentDate.Date == date.Value.Date)
                    .ToList();
            }

            if (status == "current")
            {
                appointments = appointments
                    .Where(a => !a.IsCanceled() && !a.IsCompleted())
                    .ToList();
            }
            else if (status == "completed")
            {
                appointments = appointments
                    .Where(a => a.IsCompleted())
                    .ToList();
            }
            else if (status == "canceled")
            {
                appointments = appointments
                    .Where(a => a.IsCanceled())
                    .ToList();
            }

            var analyticsAppointments = appointments.ToList();
            ViewData["TotalCount"] = analyticsAppointments.Count;
            ViewData["CurrentCount"] = analyticsAppointments.Count(a => !a.IsCanceled() && !a.IsCompleted());
            ViewData["CompletedCount"] = analyticsAppointments.Count(a => a.IsCompleted());
            ViewData["CanceledCount"] = analyticsAppointments.Count(a => a.IsCanceled());
            ViewData["AnalyticsHasFilters"] = serviceCategoryId.HasValue || doctorId.HasValue || date.HasValue || !string.IsNullOrWhiteSpace(status);

            LoadServiceCategories(serviceCategoryId);
            LoadDoctors(doctorId, serviceCategoryId);
            ViewData["AllDoctors"] = await _context.Doctors
                .OrderBy(d => d.FullName)
                .ToListAsync();
            ViewData["ServiceCategoryIdValue"] = serviceCategoryId;
            ViewData["DoctorIdValue"] = doctorId;
            ViewData["Date"] = date?.ToString("yyyy-MM-dd");
            ViewData["Status"] = status;

            return View(appointments
                .OrderBy(a => a.AppointmentDate.Date < DateTime.Today)
                .ThenBy(a => a.AppointmentDate)
                .ThenBy(a => a.Schedule!.StartTime)
                .ToList());
        }

        public async Task<IActionResult> ChooseCategory(string? search)
        {
            if (User.IsInRole(UserRoles.Administrator))
            {
                return Forbid();
            }

            var categories = _context.ServiceCategories
                .Include(c => c.Doctors)
                .Where(c => c.IsActive)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
            {
                categories = categories.Where(c =>
                    c.Name.Contains(search) ||
                    (c.Description != null && c.Description.Contains(search)) ||
                    c.Doctors.Any(d => d.FullName.Contains(search)));
            }

            ViewData["PageDescription"] = await SiteContentHelper.GetTextAsync(
                _context,
                SiteContentDefaults.AppointmentPageDescription);
            ViewData["Search"] = search;
            return View(await categories.OrderBy(c => c.Name).ToListAsync());
        }

        public async Task<IActionResult> CategoryCalendar(int categoryId, DateTime? date, int? medicalServiceId)
        {
            if (User.IsInRole(UserRoles.Administrator))
            {
                return Forbid();
            }

            var category = await _context.ServiceCategories.FirstOrDefaultAsync(c => c.Id == categoryId && c.IsActive);
            if (category == null)
            {
                return NotFound();
            }

            var selectedDate = date?.Date ?? DateTime.Today;
            var selectedServiceId = await GetValidServiceId(categoryId, medicalServiceId);
            var currentTime = DateTime.Now.TimeOfDay;
            var slots = await _context.Schedules
                .Include(s => s.Doctor)
                .ThenInclude(d => d!.ServiceCategory)
                .Include(s => s.Appointment)
                .Where(s =>
                    s.Doctor!.ServiceCategoryId == categoryId &&
                    s.Date.Date == selectedDate &&
                    s.Date.Date >= DateTime.Today &&
                    (s.Date.Date > DateTime.Today || s.StartTime > currentTime) &&
                    s.IsAvailable &&
                    s.Appointment == null)
                .OrderBy(s => s.StartTime)
                .ThenBy(s => s.Doctor!.FullName)
                .ToListAsync();

            ViewData["CategoryName"] = category.Name;
            ViewData["CategoryId"] = category.Id;
            ViewData["Date"] = selectedDate.ToString("yyyy-MM-dd");
            ViewData["MedicalServiceId"] = selectedServiceId;
            ViewData["PageDescription"] = await SiteContentHelper.GetTextAsync(
                _context,
                SiteContentDefaults.AppointmentCalendarDescription);
            ViewData["MedicalServiceList"] = await _context.MedicalServices
                .Where(s => s.ServiceCategoryId == category.Id && s.IsActive)
                .OrderBy(s => s.Name)
                .ToListAsync();
            await LoadMedicalServices(category.Id, selectedServiceId);
            return View(slots);
        }

        public async Task<IActionResult> GuestBook(int scheduleId, int? medicalServiceId)
        {
            var schedule = await GetAvailableSchedule(scheduleId);
            if (schedule == null)
            {
                return NotFound();
            }

            var selectedServiceId = await GetValidServiceId(schedule.Doctor!.ServiceCategoryId, medicalServiceId);
            await LoadMedicalServices(schedule.Doctor.ServiceCategoryId, selectedServiceId);

            return View(new GuestAppointmentViewModel
            {
                ScheduleId = schedule.Id,
                Schedule = schedule,
                MedicalServiceId = selectedServiceId
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> GuestBook(GuestAppointmentViewModel model)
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
                return View(model);
            }

            var appointment = new Appointment
            {
                PatientId = null,
                GuestLastName = model.LastName,
                GuestFirstName = model.FirstName,
                GuestMiddleName = model.MiddleName,
                GuestPhoneNumber = model.PhoneNumber,
                GuestEmail = model.Email,
                Comment = model.Comment,
                DoctorId = schedule.DoctorId,
                ScheduleId = schedule.Id,
                MedicalServiceId = model.MedicalServiceId,
                AppointmentDate = schedule.Date,
                Status = "Заплановано",
                CreatedAt = DateTime.Now
            };

            foreach (var slot in bookingSlots)
            {
                slot.IsAvailable = false;
            }

            _context.Appointments.Add(appointment);
            await _context.SaveChangesAsync();

            TempData["Message"] = "Вас записано на прийом. Очікуйте дзвінка для підтвердження.";
            return RedirectToAction("Details", "Doctors", new { id = schedule.DoctorId });
        }

        [Authorize(Roles = UserRoles.Patient)]
        public async Task<IActionResult> MyAppointments(string? filter)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var appointments = await _context.Appointments
                .Include(a => a.Doctor)
                .ThenInclude(d => d!.ServiceCategory)
                .Include(a => a.Schedule)
                .Include(a => a.Patient)
                .Include(a => a.MedicalService)
                .Include(a => a.Files)
                .Where(a => a.PatientId == userId)
                .ToListAsync();

            filter = string.IsNullOrWhiteSpace(filter) ? "current" : filter;

            if (filter == "current")
            {
                appointments = appointments
                    .Where(a => !a.IsCanceled() && !a.IsCompleted())
                    .ToList();
            }
            else if (filter == "canceled")
            {
                appointments = appointments
                    .Where(a => a.IsCanceled())
                    .ToList();
            }
            else if (filter == "completed")
            {
                appointments = appointments
                    .Where(a => a.IsCompleted())
                    .ToList();
            }

            ViewData["Filter"] = filter;

            return View(appointments
                .OrderBy(a => a.AppointmentDate.Date < DateTime.Today)
                .ThenBy(a => a.AppointmentDate)
                .ThenBy(a => a.Schedule!.StartTime)
                .ToList());
        }

        [Authorize(Roles = UserRoles.Doctor)]
        public async Task<IActionResult> DoctorAppointments(string? filter, DateTime? date)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var doctor = await _context.Doctors.FirstOrDefaultAsync(d => d.UserId == userId);

            if (doctor == null)
            {
                return View(new List<Appointment>());
            }

            var appointments = _context.Appointments
                .Include(a => a.Schedule)
                .Include(a => a.Patient)
                .Include(a => a.MedicalService)
                .Where(a => a.DoctorId == doctor.Id)
                .AsQueryable();

            filter = string.IsNullOrWhiteSpace(filter) ? "today" : filter;

            if (date.HasValue)
            {
                appointments = appointments.Where(a => a.AppointmentDate.Date == date.Value.Date);
            }

            var appointmentList = await appointments.ToListAsync();

            if (!date.HasValue && filter == "today")
            {
                appointmentList = appointmentList
                    .Where(a => a.AppointmentDate.Date == DateTime.Today)
                    .ToList();
            }
            else if (!date.HasValue && filter == "future")
            {
                appointmentList = appointmentList
                    .Where(a => !a.IsCanceled() && (a.GetAppointmentEndDateTime() ?? a.AppointmentDate) >= DateTime.Now)
                    .ToList();
            }
            else if (!date.HasValue && filter == "past")
            {
                appointmentList = appointmentList
                    .Where(a => (a.GetAppointmentEndDateTime() ?? a.AppointmentDate) < DateTime.Now)
                    .ToList();
            }

            ViewData["DoctorName"] = doctor.FullName;
            ViewData["Filter"] = filter;
            ViewData["Date"] = date?.ToString("yyyy-MM-dd");
            return View(appointmentList
                .OrderBy(a => a.AppointmentDate.Date < DateTime.Today)
                .ThenBy(a => a.AppointmentDate)
                .ThenBy(a => a.Schedule!.StartTime)
                .ToList());
        }

        [Authorize(Roles = UserRoles.Doctor)]
        public async Task<IActionResult> DoctorAppointmentDetails(int id)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var doctor = await _context.Doctors.FirstOrDefaultAsync(d => d.UserId == userId);

            if (doctor == null)
            {
                return NotFound();
            }

            var appointment = await _context.Appointments
                .Include(a => a.Schedule)
                .Include(a => a.Patient)
                .Include(a => a.MedicalService)
                .Include(a => a.Files)
                .Include(a => a.Doctor)
                .FirstOrDefaultAsync(a => a.Id == id && a.DoctorId == doctor.Id);

            if (appointment == null)
            {
                return NotFound();
            }

            var patientHistory = await GetPatientHistoryForClinicAsync(appointment);
            ViewData["PatientHistory"] = patientHistory;

            return View(appointment);
        }

        [Authorize(Roles = UserRoles.Patient)]
        public async Task<IActionResult> MyAppointmentDetails(int id)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var appointment = await _context.Appointments
                .Include(a => a.Schedule)
                .Include(a => a.Patient)
                .Include(a => a.MedicalService)
                .Include(a => a.Doctor)
                .Include(a => a.Files)
                .FirstOrDefaultAsync(a => a.Id == id && a.PatientId == userId);

            if (appointment == null)
            {
                return NotFound();
            }

            if (!appointment.IsCompleted())
            {
                return RedirectToAction(nameof(MyAppointments));
            }

            return View(appointment);
        }

        [Authorize(Roles = UserRoles.Doctor)]
        public async Task<IActionResult> DoctorPatientHistoryDetails(int id, int? returnAppointmentId)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var doctor = await _context.Doctors.FirstOrDefaultAsync(d => d.UserId == userId);

            if (doctor == null)
            {
                return NotFound();
            }

            var appointment = await _context.Appointments
                .Include(a => a.Schedule)
                .Include(a => a.Patient)
                .Include(a => a.MedicalService)
                .Include(a => a.Doctor)
                .ThenInclude(d => d!.ServiceCategory)
                .Include(a => a.Files)
                .FirstOrDefaultAsync(a => a.Id == id);

            if (appointment == null)
            {
                return NotFound();
            }

            if (!await DoctorHasAppointmentWithPatientAsync(appointment, userId))
            {
                return Forbid();
            }

            ViewData["ReturnAppointmentId"] = returnAppointmentId;
            return View(appointment);
        }

        [Authorize]
        public async Task<IActionResult> DownloadAppointmentFile(int id)
        {
            var file = await _context.AppointmentFiles
                .Include(f => f.Appointment)
                .ThenInclude(a => a!.Doctor)
                .Include(f => f.Appointment)
                .ThenInclude(a => a!.Patient)
                .FirstOrDefaultAsync(f => f.Id == id);

            if (file == null || file.Appointment == null)
            {
                return NotFound();
            }

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var canOpen =
                User.IsInRole(UserRoles.Administrator) ||
                file.Appointment.PatientId == userId ||
                file.Appointment.Doctor?.UserId == userId ||
                (User.IsInRole(UserRoles.Doctor) && await DoctorHasAppointmentWithPatientAsync(file.Appointment, userId));

            if (!canOpen)
            {
                return Forbid();
            }

            var fullPath = Path.Combine(_environment.ContentRootPath, file.FilePath);
            if (!System.IO.File.Exists(fullPath))
            {
                return NotFound();
            }

            Response.Headers.ContentDisposition = $"inline; filename=\"{file.FileName}\"";
            return PhysicalFile(fullPath, GetFileContentType(file), enableRangeProcessing: true);
        }

        [Authorize(Roles = $"{UserRoles.Doctor},{UserRoles.Administrator}")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteAppointmentFile(int id, int appointmentId)
        {
            var file = await _context.AppointmentFiles
                .Include(f => f.Appointment)
                .ThenInclude(a => a!.Doctor)
                .FirstOrDefaultAsync(f => f.Id == id && f.AppointmentId == appointmentId);

            if (file == null || file.Appointment == null)
            {
                return NotFound();
            }

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var canDelete =
                User.IsInRole(UserRoles.Administrator) ||
                file.Appointment.Doctor?.UserId == userId;

            if (!canDelete)
            {
                return Forbid();
            }

            var fullPath = Path.Combine(_environment.ContentRootPath, file.FilePath);
            if (System.IO.File.Exists(fullPath))
            {
                System.IO.File.Delete(fullPath);
            }

            _context.AppointmentFiles.Remove(file);
            await _context.SaveChangesAsync();

            TempData["Message"] = "Файл видалено.";
            return RedirectToAction(nameof(DoctorAppointmentDetails), new { id = appointmentId });
        }

        [Authorize(Roles = UserRoles.Doctor)]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SaveMedicalInfo(
            int id,
            string? complaints,
            string? doctorNotes,
            string? diagnosis,
            string? prescription,
            List<IFormFile>? researchFiles)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var doctor = await _context.Doctors.FirstOrDefaultAsync(d => d.UserId == userId);

            if (doctor == null)
            {
                return NotFound();
            }

            var appointment = await _context.Appointments
                .FirstOrDefaultAsync(a => a.Id == id && a.DoctorId == doctor.Id);

            if (appointment == null)
            {
                return NotFound();
            }

            appointment.Complaints = complaints;
            appointment.DoctorNotes = doctorNotes;
            appointment.Diagnosis = diagnosis;
            appointment.Prescription = prescription;

            if (researchFiles != null && researchFiles.Any(f => f.Length > 0))
            {
                var files = await SaveAppointmentFilesAsync(id, researchFiles);
                foreach (var file in files)
                {
                    _context.AppointmentFiles.Add(file);
                }
            }

            await _context.SaveChangesAsync();
            TempData["Message"] = "Інформацію запису оновлено.";

            return RedirectToAction(nameof(DoctorAppointmentDetails), new { id });
        }

        [Authorize(Roles = UserRoles.Doctor)]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CompleteByDoctor(int id)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var doctor = await _context.Doctors.FirstOrDefaultAsync(d => d.UserId == userId);

            if (doctor == null)
            {
                return NotFound();
            }

            var appointment = await _context.Appointments
                .FirstOrDefaultAsync(a => a.Id == id && a.DoctorId == doctor.Id);

            if (appointment == null)
            {
                return NotFound();
            }

            if (!appointment.IsCanceled())
            {
                appointment.Status = "Завершено";
                await _context.SaveChangesAsync();
            }

            return RedirectToAction(nameof(DoctorAppointmentDetails), new { id });
        }

        [Authorize(Roles = UserRoles.Patient)]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Book(int scheduleId, int? medicalServiceId)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var schedule = await GetAvailableSchedule(scheduleId);

            if (schedule == null)
            {
                TempData["Message"] = "Цей час уже зайнятий.";
                return RedirectToAction(nameof(MyAppointments));
            }

            var selectedServiceId = await GetValidServiceId(schedule.Doctor!.ServiceCategoryId, medicalServiceId);
            var service = await GetValidServiceAsync(schedule.Doctor.ServiceCategoryId, selectedServiceId);
            if (service == null)
            {
                TempData["Message"] = "Оберіть послугу перед записом.";
                return RedirectToAction(nameof(CategoryCalendar), new
                {
                    categoryId = schedule.Doctor.ServiceCategoryId,
                    date = schedule.Date.ToString("yyyy-MM-dd")
                });
            }

            var bookingSlots = await GetBookingSlotsAsync(schedule, service);
            if (!bookingSlots.Any())
            {
                TempData["Message"] = "Для цієї послуги недостатньо вільного часу підряд.";
                return RedirectToAction(nameof(CategoryCalendar), new
                {
                    categoryId = schedule.Doctor.ServiceCategoryId,
                    date = schedule.Date.ToString("yyyy-MM-dd")
                });
            }

            var appointment = new Appointment
            {
                PatientId = userId!,
                DoctorId = schedule.DoctorId,
                ScheduleId = schedule.Id,
                MedicalServiceId = selectedServiceId,
                AppointmentDate = schedule.Date,
                Status = "Заплановано",
                CreatedAt = DateTime.Now
            };

            foreach (var slot in bookingSlots)
            {
                slot.IsAvailable = false;
            }

            _context.Appointments.Add(appointment);
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(MyAppointments));
        }

        [Authorize(Roles = UserRoles.Patient)]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Cancel(int id)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var appointment = await _context.Appointments
                .Include(a => a.Schedule)
                .FirstOrDefaultAsync(a => a.Id == id);

            if (appointment == null)
            {
                return NotFound();
            }

            if (appointment.PatientId != userId)
            {
                return Forbid();
            }

            if (appointment.IsCompleted())
            {
                return RedirectToAction(nameof(MyAppointments));
            }

            appointment.Status = "Скасовано";
            if (appointment.Schedule != null)
            {
                appointment.Schedule.IsAvailable = false;
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(MyAppointments));
        }

        [Authorize(Roles = UserRoles.Administrator)]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AdminCancel(
            int id,
            int? serviceCategoryId,
            int? doctorId,
            DateTime? date,
            string? status)
        {
            var appointment = await _context.Appointments
                .Include(a => a.Schedule)
                .Include(a => a.MedicalService)
                .FirstOrDefaultAsync(a => a.Id == id);

            if (appointment == null)
            {
                return NotFound();
            }

            if (!appointment.IsCompleted())
            {
                appointment.Status = "Скасовано";
                await KeepAppointmentSlotsUnavailableAsync(appointment);
                await _context.SaveChangesAsync();
            }

            return RedirectToAction(nameof(Index), new
            {
                serviceCategoryId,
                doctorId,
                date = date?.ToString("yyyy-MM-dd"),
                status
            });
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

        private async Task KeepAppointmentSlotsUnavailableAsync(Appointment appointment)
        {
            if (appointment.Schedule == null)
            {
                return;
            }

            var duration = appointment.MedicalService?.DurationMinutes ?? 30;
            var requiredSlots = Math.Max(1, (int)Math.Ceiling(duration / 30.0));
            var endTime = appointment.Schedule.StartTime.Add(TimeSpan.FromMinutes(requiredSlots * 30));

            var slots = await _context.Schedules
                .Where(s =>
                    s.DoctorId == appointment.DoctorId &&
                    s.Date.Date == appointment.AppointmentDate.Date &&
                    s.StartTime >= appointment.Schedule.StartTime &&
                    s.StartTime < endTime)
                .ToListAsync();

            foreach (var slot in slots)
            {
                slot.IsAvailable = false;
            }
        }

        private async Task LoadMedicalServices(int categoryId, int? selectedId = null)
        {
            var services = await _context.MedicalServices
                .Where(s => s.ServiceCategoryId == categoryId && s.IsActive)
                .OrderBy(s => s.Name)
                .ToListAsync();

            ViewData["MedicalServices"] = new SelectList(services, "Id", "Name", selectedId);
        }

        private async Task<List<Appointment>> GetPatientHistoryForClinicAsync(Appointment appointment)
        {
            var patientId = appointment.PatientId;
            var phone = NormalizePhone(appointment.Patient?.PhoneNumber ?? appointment.GuestPhoneNumber);
            var patientName = NormalizeName(
                appointment.Patient != null
                    ? appointment.Patient.GetFullName()
                    : string.Join(" ", new[] { appointment.GuestLastName, appointment.GuestFirstName, appointment.GuestMiddleName }
                        .Where(part => !string.IsNullOrWhiteSpace(part))));

            var appointments = await _context.Appointments
                .Include(a => a.Schedule)
                .Include(a => a.MedicalService)
                .Include(a => a.Files)
                .Include(a => a.Patient)
                .Include(a => a.Doctor)
                .ThenInclude(d => d!.ServiceCategory)
                .Where(a => a.Id != appointment.Id)
                .ToListAsync();

            var history = appointments
                .Where(a =>
                    (!string.IsNullOrWhiteSpace(patientId) && a.PatientId == patientId) ||
                    (!string.IsNullOrWhiteSpace(phone) && NormalizePhone(a.Patient?.PhoneNumber ?? a.GuestPhoneNumber) == phone) ||
                    (!string.IsNullOrWhiteSpace(patientName) && NormalizeName(a.Patient != null
                        ? a.Patient.GetFullName()
                        : string.Join(" ", new[] { a.GuestLastName, a.GuestFirstName, a.GuestMiddleName }
                            .Where(part => !string.IsNullOrWhiteSpace(part)))) == patientName))
                .OrderByDescending(a => a.AppointmentDate)
                .ThenByDescending(a => a.Schedule!.StartTime)
                .ToList();

            if (!history.Any())
            {
                ViewData["PatientHistoryDebug"] = string.IsNullOrWhiteSpace(phone)
                    ? "Для пошуку історії немає збереженого телефону або попередніх записів цього пацієнта в клініці."
                    : null;
            }

            return history;
        }

        private async Task<bool> DoctorHasAppointmentWithPatientAsync(Appointment patientAppointment, string? doctorUserId)
        {
            if (string.IsNullOrWhiteSpace(doctorUserId))
            {
                return false;
            }

            var doctor = await _context.Doctors.FirstOrDefaultAsync(d => d.UserId == doctorUserId);
            if (doctor == null)
            {
                return false;
            }

            if (patientAppointment.DoctorId == doctor.Id)
            {
                return true;
            }

            var patientId = patientAppointment.PatientId;
            var phone = NormalizePhone(patientAppointment.Patient?.PhoneNumber ?? patientAppointment.GuestPhoneNumber);
            var patientName = NormalizeName(
                patientAppointment.Patient != null
                    ? patientAppointment.Patient.GetFullName()
                    : string.Join(" ", new[] { patientAppointment.GuestLastName, patientAppointment.GuestFirstName, patientAppointment.GuestMiddleName }
                        .Where(part => !string.IsNullOrWhiteSpace(part))));

            var doctorAppointments = await _context.Appointments
                .Include(a => a.Patient)
                .Where(a => a.DoctorId == doctor.Id)
                .ToListAsync();

            return doctorAppointments.Any(a =>
                (!string.IsNullOrWhiteSpace(patientId) && a.PatientId == patientId) ||
                (!string.IsNullOrWhiteSpace(phone) && NormalizePhone(a.Patient?.PhoneNumber ?? a.GuestPhoneNumber) == phone) ||
                (!string.IsNullOrWhiteSpace(patientName) && NormalizeName(a.Patient != null
                    ? a.Patient.GetFullName()
                    : string.Join(" ", new[] { a.GuestLastName, a.GuestFirstName, a.GuestMiddleName }
                        .Where(part => !string.IsNullOrWhiteSpace(part)))) == patientName));
        }

        private static string NormalizePhone(string? phone)
        {
            if (string.IsNullOrWhiteSpace(phone))
            {
                return string.Empty;
            }

            var digits = new string(phone.Where(char.IsDigit).ToArray());

            if (digits.Length == 10 && digits.StartsWith("0"))
            {
                digits = $"38{digits}";
            }

            return digits;
        }

        private static string NormalizeName(string? name)
        {
            return string.IsNullOrWhiteSpace(name)
                ? string.Empty
                : string.Join(" ", name.Trim().ToLowerInvariant().Split(' ', StringSplitOptions.RemoveEmptyEntries));
        }

        private async Task<List<AppointmentFile>> SaveAppointmentFilesAsync(int appointmentId, List<IFormFile> files)
        {
            var savedFiles = new List<AppointmentFile>();
            var allowedExtensions = new[] { ".pdf", ".jpg", ".jpeg", ".png", ".doc", ".docx" };
            var uploadRoot = Path.Combine(_environment.ContentRootPath, "App_Data", "appointment-files");
            Directory.CreateDirectory(uploadRoot);

            foreach (var file in files.Where(f => f.Length > 0))
            {
                var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
                if (!allowedExtensions.Contains(extension))
                {
                    ModelState.AddModelError(string.Empty, $"Файл {file.FileName} має непідтримуваний формат.");
                    continue;
                }

                if (file.Length > 10 * 1024 * 1024)
                {
                    ModelState.AddModelError(string.Empty, $"Файл {file.FileName} перевищує 10 МБ.");
                    continue;
                }

                var storedFileName = $"{Guid.NewGuid()}{extension}";
                var fullPath = Path.Combine(uploadRoot, storedFileName);

                await using (var stream = System.IO.File.Create(fullPath))
                {
                    await file.CopyToAsync(stream);
                }

                savedFiles.Add(new AppointmentFile
                {
                    AppointmentId = appointmentId,
                    FileName = Path.GetFileName(file.FileName),
                    FilePath = Path.Combine("App_Data", "appointment-files", storedFileName),
                    ContentType = file.ContentType,
                    UploadedAt = DateTime.Now
                });
            }

            return savedFiles;
        }

        private static string GetFileContentType(AppointmentFile file)
        {
            if (!string.IsNullOrWhiteSpace(file.ContentType))
            {
                return file.ContentType;
            }

            return Path.GetExtension(file.FileName).ToLowerInvariant() switch
            {
                ".pdf" => "application/pdf",
                ".jpg" => "image/jpeg",
                ".jpeg" => "image/jpeg",
                ".png" => "image/png",
                ".doc" => "application/msword",
                ".docx" => "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
                _ => "application/octet-stream"
            };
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
    }
}
