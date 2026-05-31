using DoctorApp.Data;
using DoctorApp.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DoctorApp.Controllers
{
    public class CallbackRequestsController : Controller
    {
        private readonly ApplicationDbContext _context;

        public CallbackRequestsController(ApplicationDbContext context)
        {
            _context = context;
        }

        [Authorize(Roles = UserRoles.Administrator)]
        public async Task<IActionResult> Index(string? filter, string? sortOrder, DateTime? date)
        {
            filter = string.IsNullOrWhiteSpace(filter) ? "pending" : filter;
            sortOrder = string.IsNullOrWhiteSpace(sortOrder) ? "newest" : sortOrder;

            var requestsQuery = _context.CallbackRequests.AsQueryable();

            if (filter == "pending")
            {
                requestsQuery = requestsQuery.Where(r => !r.IsProcessed);
            }
            else if (filter == "processed")
            {
                requestsQuery = requestsQuery.Where(r => r.IsProcessed);
            }

            if (date.HasValue)
            {
                requestsQuery = requestsQuery.Where(r => r.CreatedAt.Date == date.Value.Date);
            }

            requestsQuery = sortOrder == "oldest"
                ? requestsQuery.OrderBy(r => r.CreatedAt)
                : requestsQuery.OrderByDescending(r => r.CreatedAt);

            ViewData["Filter"] = filter;
            ViewData["SortOrder"] = sortOrder;
            ViewData["Date"] = date?.ToString("yyyy-MM-dd");
            ViewData["PendingCount"] = await _context.CallbackRequests.CountAsync(r => !r.IsProcessed);
            ViewData["ProcessedCount"] = await _context.CallbackRequests.CountAsync(r => r.IsProcessed);

            var requests = await requestsQuery.ToListAsync();

            return View(requests);
        }

        [HttpPost]
        [Authorize(Roles = UserRoles.Administrator)]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MarkProcessed(int id, string? filter, string? sortOrder, DateTime? date)
        {
            var request = await _context.CallbackRequests.FindAsync(id);
            if (request == null)
            {
                return NotFound();
            }

            request.IsProcessed = true;
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index), new
            {
                filter,
                sortOrder,
                date = date?.ToString("yyyy-MM-dd")
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(CallbackRequest request, string? returnUrl = null)
        {
            if (ModelState.IsValid)
            {
                _context.CallbackRequests.Add(request);
                await _context.SaveChangesAsync();
                TempData["CallbackMessage"] = "Дякуємо. Ми зателефонуємо вам найближчим часом.";
            }
            else
            {
                TempData["CallbackMessage"] = "Перевірте правильність номера телефону.";
            }

            if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
            {
                return LocalRedirect(returnUrl);
            }

            return RedirectToAction("Index", "Home");
        }
    }
}
