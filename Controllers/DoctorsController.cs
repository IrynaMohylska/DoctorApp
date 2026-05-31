using DoctorApp.Areas.Identity.Pages.Account;
using DoctorApp.Data;
using DoctorApp.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace DoctorApp.Controllers
{
    public class DoctorsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public DoctorsController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        public async Task<IActionResult> Index()
        {
            ViewData["PageDescription"] = await SiteContentHelper.GetTextAsync(
                _context,
                SiteContentDefaults.DoctorsPageDescription);

            var doctors = _context.Doctors
                .Include(d => d.ServiceCategory)
                .OrderBy(d => d.FullName);

            return View(await doctors.ToListAsync());
        }

        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var doctor = await _context.Doctors
                .Include(d => d.ServiceCategory)
                .ThenInclude(c => c!.Services.Where(s => s.IsActive))
                .Include(d => d.Schedules.OrderBy(s => s.Date).ThenBy(s => s.StartTime))
                .ThenInclude(s => s.Appointment)
                .FirstOrDefaultAsync(d => d.Id == id);

            if (doctor == null)
            {
                return NotFound();
            }

            return View(doctor);
        }

        [Authorize(Roles = UserRoles.Administrator)]
        public IActionResult Create()
        {
            LoadServiceCategories();
            return View(new DoctorCreateViewModel());
        }

        [HttpPost]
        [Authorize(Roles = UserRoles.Administrator)]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(DoctorCreateViewModel model)
        {
            if (ModelState.IsValid)
            {
                var fullName = model.GetFullName();
                var photoUrl = await SaveDoctorPhotoAsync(model.PhotoFile);
                if (!ModelState.IsValid)
                {
                    LoadServiceCategories(model.ServiceCategoryId);
                    return View(model);
                }

                var user = new ApplicationUser
                {
                    UserName = model.Email,
                    Email = model.Email,
                    PhoneNumber = model.PhoneNumber,
                    LastName = model.LastName,
                    FirstName = model.FirstName,
                    MiddleName = model.MiddleName
                };

                var result = await _userManager.CreateAsync(user, model.Password);
                if (result.Succeeded)
                {
                    await _userManager.AddToRoleAsync(user, UserRoles.Doctor);

                    var doctor = new Doctor
                    {
                        FullName = fullName,
                        Position = model.Position,
                        ServiceCategoryId = model.ServiceCategoryId,
                        Experience = model.Experience,
                        Description = model.Description,
                        PhotoUrl = photoUrl ?? model.PhotoUrl,
                        UserId = user.Id
                    };

                    _context.Doctors.Add(doctor);
                    await _context.SaveChangesAsync();
                    return RedirectToAction(nameof(Index));
                }

                foreach (var error in result.Errors)
                {
                    ModelState.AddModelError(string.Empty, RegisterModel.TranslateIdentityError(error));
                }
            }

            LoadServiceCategories(model.ServiceCategoryId);
            return View(model);
        }

        [Authorize(Roles = UserRoles.Administrator)]
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var doctor = await _context.Doctors.FindAsync(id);
            if (doctor == null)
            {
                return NotFound();
            }

            LoadServiceCategories(doctor.ServiceCategoryId);
            return View(doctor);
        }

        [HttpPost]
        [Authorize(Roles = UserRoles.Administrator)]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Doctor doctor, IFormFile? photoFile)
        {
            if (id != doctor.Id)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                try
                {
                    var photoUrl = await SaveDoctorPhotoAsync(photoFile);
                    if (!ModelState.IsValid)
                    {
                        LoadServiceCategories(doctor.ServiceCategoryId);
                        return View(doctor);
                    }

                    if (!string.IsNullOrWhiteSpace(photoUrl))
                    {
                        doctor.PhotoUrl = photoUrl;
                    }

                    _context.Update(doctor);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!await DoctorExists(doctor.Id))
                    {
                        return NotFound();
                    }

                    throw;
                }

                return RedirectToAction(nameof(Index));
            }

            LoadServiceCategories(doctor.ServiceCategoryId);
            return View(doctor);
        }

        [Authorize(Roles = UserRoles.Administrator)]
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var doctor = await _context.Doctors
                .Include(d => d.ServiceCategory)
                .FirstOrDefaultAsync(d => d.Id == id);

            if (doctor == null)
            {
                return NotFound();
            }

            return View(doctor);
        }

        [HttpPost, ActionName("Delete")]
        [Authorize(Roles = UserRoles.Administrator)]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var doctor = await _context.Doctors.FindAsync(id);
            if (doctor != null)
            {
                _context.Doctors.Remove(doctor);
                await _context.SaveChangesAsync();
            }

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

        private async Task<bool> DoctorExists(int id)
        {
            return await _context.Doctors.AnyAsync(e => e.Id == id);
        }

        private async Task<string?> SaveDoctorPhotoAsync(IFormFile? photoFile)
        {
            if (photoFile == null || photoFile.Length == 0)
            {
                return null;
            }

            var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".webp" };
            var extension = Path.GetExtension(photoFile.FileName).ToLowerInvariant();
            if (!allowedExtensions.Contains(extension))
            {
                ModelState.AddModelError(string.Empty, "Фото повинно бути у форматі JPG, PNG або WEBP.");
                return null;
            }

            var uploadsPath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads", "doctors");
            Directory.CreateDirectory(uploadsPath);

            var fileName = $"{Guid.NewGuid()}{extension}";
            var filePath = Path.Combine(uploadsPath, fileName);

            await using var stream = new FileStream(filePath, FileMode.Create);
            await photoFile.CopyToAsync(stream);

            return $"/uploads/doctors/{fileName}";
        }
    }
}
