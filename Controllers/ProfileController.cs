using System.Security.Claims;
using DoctorApp.Data;
using DoctorApp.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DoctorApp.Controllers
{
    [Authorize]
    public class ProfileController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly SignInManager<ApplicationUser> _signInManager;

        public ProfileController(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager)
        {
            _context = context;
            _userManager = userManager;
            _signInManager = signInManager;
        }

        public async Task<IActionResult> Index()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return Challenge();
            }

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var appointments = (await _context.Appointments
                .Include(a => a.Doctor)
                .ThenInclude(d => d!.ServiceCategory)
                .Include(a => a.Schedule)
                .Include(a => a.MedicalService)
                .Where(a =>
                    a.PatientId == userId &&
                    a.AppointmentDate.Date >= DateTime.Today &&
                    a.Status != "Скасовано")
                .OrderBy(a => a.AppointmentDate)
                .ThenBy(a => a.Schedule!.StartTime)
                .ToListAsync())
                .Where(a => !a.IsCompleted())
                .Take(3)
                .ToList();

            var doctor = await _context.Doctors
                .Include(d => d.ServiceCategory)
                .FirstOrDefaultAsync(d => d.UserId == userId);

            if (doctor != null)
            {
                var doctorAppointments = await _context.Appointments
                    .Include(a => a.Schedule)
                    .Include(a => a.Patient)
                    .Include(a => a.MedicalService)
                    .Where(a => a.DoctorId == doctor.Id)
                    .ToListAsync();

                var todayAppointments = doctorAppointments
                    .Where(a => a.AppointmentDate.Date == DateTime.Today && !a.IsCanceled())
                    .ToList();

                var nextAppointment = doctorAppointments
                    .Where(a => !a.IsCanceled() && !a.IsCompleted())
                    .OrderBy(a => a.AppointmentDate)
                    .ThenBy(a => a.Schedule!.StartTime)
                    .FirstOrDefault();

                ViewData["TodayAppointmentsCount"] = todayAppointments.Count;
                ViewData["NextDoctorAppointment"] = nextAppointment;
            }

            ViewData["Appointments"] = appointments;
            ViewData["Doctor"] = doctor;
            return View(user);
        }

        public async Task<IActionResult> Edit()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return Challenge();
            }

            var model = new ProfileEditViewModel
            {
                LastName = user.LastName,
                FirstName = user.FirstName,
                MiddleName = user.MiddleName,
                PhoneNumber = user.PhoneNumber,
                BirthDate = user.BirthDate,
                Address = user.Address
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(ProfileEditViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return Challenge();
            }

            user.LastName = model.LastName;
            user.FirstName = model.FirstName;
            user.MiddleName = model.MiddleName;
            user.PhoneNumber = model.PhoneNumber;
            user.BirthDate = model.BirthDate;
            user.Address = model.Address;

            var result = await _userManager.UpdateAsync(user);
            if (!result.Succeeded)
            {
                foreach (var error in result.Errors)
                {
                    ModelState.AddModelError(string.Empty, error.Description);
                }

                return View(model);
            }

            TempData["Message"] = "Профіль оновлено.";
            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> ChangeEmail()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return Challenge();
            }

            return View(new ChangeEmailViewModel
            {
                CurrentEmail = user.Email,
                NewEmail = user.Email ?? string.Empty
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangeEmail(ChangeEmailViewModel model)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return Challenge();
            }

            model.CurrentEmail = user.Email;

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var newEmail = model.NewEmail.Trim();
            if (string.Equals(user.Email, newEmail, StringComparison.OrdinalIgnoreCase))
            {
                TempData["Message"] = "Електронна пошта не змінилася.";
                return RedirectToAction(nameof(Index));
            }

            var passwordIsValid = await _userManager.CheckPasswordAsync(user, model.CurrentPassword);
            if (!passwordIsValid)
            {
                ModelState.AddModelError(nameof(model.CurrentPassword), "Поточний пароль вказано неправильно.");
                return View(model);
            }

            var existingUser = await _userManager.FindByEmailAsync(newEmail);
            if (existingUser != null && existingUser.Id != user.Id)
            {
                ModelState.AddModelError(nameof(model.NewEmail), "Користувач із такою електронною поштою вже існує.");
                return View(model);
            }

            var emailResult = await _userManager.SetEmailAsync(user, newEmail);
            if (!emailResult.Succeeded)
            {
                AddIdentityErrors(emailResult);
                return View(model);
            }

            var userNameResult = await _userManager.SetUserNameAsync(user, newEmail);
            if (!userNameResult.Succeeded)
            {
                AddIdentityErrors(userNameResult);
                return View(model);
            }

            await _signInManager.RefreshSignInAsync(user);
            TempData["Message"] = "Електронну пошту оновлено. Надалі використовуйте її для входу.";
            return RedirectToAction(nameof(Index));
        }

        public IActionResult ChangePassword()
        {
            return View(new ChangePasswordViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangePassword(ChangePasswordViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return Challenge();
            }

            var result = await _userManager.ChangePasswordAsync(user, model.CurrentPassword, model.NewPassword);
            if (!result.Succeeded)
            {
                AddIdentityErrors(result);
                return View(model);
            }

            await _signInManager.RefreshSignInAsync(user);
            TempData["Message"] = "Пароль успішно змінено.";
            return RedirectToAction(nameof(Index));
        }

        private void AddIdentityErrors(IdentityResult result)
        {
            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(string.Empty, TranslateIdentityError(error));
            }
        }

        private static string TranslateIdentityError(IdentityError error)
        {
            return error.Code switch
            {
                nameof(IdentityErrorDescriber.PasswordMismatch) => "Поточний пароль вказано неправильно.",
                nameof(IdentityErrorDescriber.DuplicateUserName) => "Користувач із такою електронною поштою вже існує.",
                nameof(IdentityErrorDescriber.DuplicateEmail) => "Користувач із такою електронною поштою вже існує.",
                nameof(IdentityErrorDescriber.PasswordTooShort) => "Пароль занадто короткий.",
                nameof(IdentityErrorDescriber.PasswordRequiresDigit) => "Пароль повинен містити хоча б одну цифру.",
                nameof(IdentityErrorDescriber.PasswordRequiresLower) => "Пароль повинен містити малу літеру.",
                nameof(IdentityErrorDescriber.PasswordRequiresUpper) => "Пароль повинен містити велику літеру.",
                nameof(IdentityErrorDescriber.PasswordRequiresNonAlphanumeric) => "Пароль повинен містити спеціальний символ.",
                "PasswordRequiresLatinCharacters" => "Пароль повинен містити лише латинські літери, цифри та символи без кирилиці.",
                _ => error.Description
            };
        }
    }
}
