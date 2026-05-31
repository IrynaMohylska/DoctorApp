using DoctorApp.Data;
using DoctorApp.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DoctorApp.Controllers
{
    public class ServicesController : Controller
    {
        private readonly ApplicationDbContext _context;

        public ServicesController(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            ViewData["PageDescription"] = await SiteContentHelper.GetTextAsync(
                _context,
                SiteContentDefaults.ServicesPageDescription);

            var categories = await _context.ServiceCategories
                .Include(c => c.Services.Where(s => s.IsActive))
                .Where(c => c.IsActive)
                .OrderBy(c => c.Name)
                .ToListAsync();

            foreach (var category in categories)
            {
                category.Services = category.Services
                    .OrderBy(s => s.Name)
                    .ToList();
            }

            return View(categories);
        }

        public async Task<IActionResult> Details(int id)
        {
            var category = await _context.ServiceCategories
                .Include(c => c.Services.Where(s => s.IsActive))
                .FirstOrDefaultAsync(c => c.Id == id && c.IsActive);

            if (category == null)
            {
                return NotFound();
            }

            category.Services = category.Services
                .OrderBy(s => s.Name)
                .ToList();

            return View(category);
        }
    }
}
