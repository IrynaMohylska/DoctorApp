using System.Diagnostics;
using DoctorApp.Data;
using DoctorApp.Models;
using Microsoft.AspNetCore.Mvc;

namespace DoctorApp.Controllers
{
    public class HomeController : Controller
    {
        private readonly ILogger<HomeController> _logger;
        private readonly ApplicationDbContext _context;

        public HomeController(ILogger<HomeController> logger, ApplicationDbContext context)
        {
            _logger = logger;
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var texts = await SiteContentHelper.GetTextsAsync(
                _context,
                SiteContentDefaults.HomeFeature1Title,
                SiteContentDefaults.HomeFeature1Text,
                SiteContentDefaults.HomeFeature2Title,
                SiteContentDefaults.HomeFeature2Text,
                SiteContentDefaults.HomeFeature3Title,
                SiteContentDefaults.HomeFeature3Text);

            ViewData["HomeFeature1Title"] = texts[SiteContentDefaults.HomeFeature1Title];
            ViewData["HomeFeature1Text"] = texts[SiteContentDefaults.HomeFeature1Text];
            ViewData["HomeFeature2Title"] = texts[SiteContentDefaults.HomeFeature2Title];
            ViewData["HomeFeature2Text"] = texts[SiteContentDefaults.HomeFeature2Text];
            ViewData["HomeFeature3Title"] = texts[SiteContentDefaults.HomeFeature3Title];
            ViewData["HomeFeature3Text"] = texts[SiteContentDefaults.HomeFeature3Text];

            return View();
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
