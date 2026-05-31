using DoctorApp.Data;
using DoctorApp.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace DoctorApp.Controllers
{
    [Authorize(Roles = UserRoles.Administrator)]
    public class MedicalServicesController : Controller
    {
        private readonly ApplicationDbContext _context;

        public MedicalServicesController(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index(string? search, int? serviceCategoryId, string? activeStatus, string? sortOrder)
        {
            var servicesQuery = _context.MedicalServices
                .Include(s => s.ServiceCategory)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
            {
                servicesQuery = servicesQuery.Where(s =>
                    s.Name.Contains(search) ||
                    (s.Description != null && s.Description.Contains(search)) ||
                    (s.ServiceCategory != null && s.ServiceCategory.Name.Contains(search)));
            }

            if (serviceCategoryId.HasValue)
            {
                servicesQuery = servicesQuery.Where(s => s.ServiceCategoryId == serviceCategoryId.Value);
            }

            if (activeStatus == "active")
            {
                servicesQuery = servicesQuery.Where(s => s.IsActive);
            }
            else if (activeStatus == "inactive")
            {
                servicesQuery = servicesQuery.Where(s => !s.IsActive);
            }

            ViewData["Search"] = search;
            ViewData["ServiceCategoryIdValue"] = serviceCategoryId;
            ViewData["ActiveStatus"] = activeStatus;
            ViewData["SortOrder"] = sortOrder;
            LoadCategories(serviceCategoryId);

            servicesQuery = sortOrder switch
            {
                "name" => servicesQuery.OrderBy(s => s.Name),
                "name_desc" => servicesQuery.OrderByDescending(s => s.Name),
                "category" => servicesQuery.OrderBy(s => s.ServiceCategory!.Name).ThenBy(s => s.Name),
                "category_desc" => servicesQuery.OrderByDescending(s => s.ServiceCategory!.Name).ThenBy(s => s.Name),
                "price" => servicesQuery.OrderBy(s => s.Price).ThenBy(s => s.Name),
                "price_desc" => servicesQuery.OrderByDescending(s => s.Price).ThenBy(s => s.Name),
                "duration" => servicesQuery.OrderBy(s => s.DurationMinutes).ThenBy(s => s.Name),
                "duration_desc" => servicesQuery.OrderByDescending(s => s.DurationMinutes).ThenBy(s => s.Name),
                "inactive_first" => servicesQuery.OrderBy(s => s.IsActive).ThenBy(s => s.Name),
                "active_first" => servicesQuery.OrderByDescending(s => s.IsActive).ThenBy(s => s.Name),
                _ => servicesQuery.OrderBy(s => s.ServiceCategory!.Name).ThenBy(s => s.Name)
            };

            var services = await servicesQuery.ToListAsync();

            return View(services);
        }

        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var service = await _context.MedicalServices
                .Include(s => s.ServiceCategory)
                .FirstOrDefaultAsync(s => s.Id == id);

            if (service == null)
            {
                return NotFound();
            }

            return View(service);
        }

        public IActionResult Create()
        {
            LoadCategories();
            return View(new MedicalService { DurationMinutes = 30, IsActive = true });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(MedicalService service)
        {
            if (ModelState.IsValid)
            {
                _context.MedicalServices.Add(service);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }

            LoadCategories(service.ServiceCategoryId);
            return View(service);
        }

        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var service = await _context.MedicalServices.FindAsync(id);
            if (service == null)
            {
                return NotFound();
            }

            LoadCategories(service.ServiceCategoryId);
            return View(service);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, MedicalService service)
        {
            if (id != service.Id)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(service);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!await MedicalServiceExists(service.Id))
                    {
                        return NotFound();
                    }

                    throw;
                }

                return RedirectToAction(nameof(Index));
            }

            LoadCategories(service.ServiceCategoryId);
            return View(service);
        }

        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var service = await _context.MedicalServices
                .Include(s => s.ServiceCategory)
                .FirstOrDefaultAsync(s => s.Id == id);

            if (service == null)
            {
                return NotFound();
            }

            return View(service);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var service = await _context.MedicalServices.FindAsync(id);
            if (service != null)
            {
                _context.MedicalServices.Remove(service);
                await _context.SaveChangesAsync();
            }

            return RedirectToAction(nameof(Index));
        }

        private void LoadCategories(int? selectedId = null)
        {
            ViewData["ServiceCategoryId"] = new SelectList(
                _context.ServiceCategories.OrderBy(c => c.Name),
                "Id",
                "Name",
                selectedId);
        }

        private async Task<bool> MedicalServiceExists(int id)
        {
            return await _context.MedicalServices.AnyAsync(e => e.Id == id);
        }
    }
}
