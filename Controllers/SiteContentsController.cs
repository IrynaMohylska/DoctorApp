using DoctorApp.Data;
using DoctorApp.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DoctorApp.Controllers
{
    [Authorize(Roles = UserRoles.Administrator)]
    public class SiteContentsController : Controller
    {
        private readonly ApplicationDbContext _context;

        public SiteContentsController(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            await EnsureDefaultContentAsync();

            var contents = await _context.SiteContents
                .OrderBy(c => c.SortOrder)
                .ToListAsync();

            return View(contents);
        }

        public async Task<IActionResult> Edit(int id)
        {
            var content = await _context.SiteContents.FindAsync(id);
            if (content == null)
            {
                return NotFound();
            }

            return View(content);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, SiteContent model)
        {
            if (id != model.Id)
            {
                return NotFound();
            }

            var content = await _context.SiteContents.FindAsync(id);
            if (content == null)
            {
                return NotFound();
            }

            if (!ModelState.IsValid)
            {
                model.Key = content.Key;
                model.Label = content.Label;
                model.SortOrder = content.SortOrder;
                return View(model);
            }

            content.Text = model.Text;
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditInline(string key, string text, string? returnUrl)
        {
            var defaultItem = SiteContentDefaults.Items.FirstOrDefault(item => item.Key == key);
            if (defaultItem == null)
            {
                return NotFound();
            }

            var content = await _context.SiteContents.FirstOrDefaultAsync(item => item.Key == key);
            if (content == null)
            {
                content = new SiteContent
                {
                    Key = defaultItem.Key,
                    Label = defaultItem.Label,
                    SortOrder = defaultItem.SortOrder
                };
                _context.SiteContents.Add(content);
            }

            content.Text = text;
            await _context.SaveChangesAsync();

            if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
            {
                return LocalRedirect(returnUrl);
            }

            return RedirectToAction("Index", "Home");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditInlineBlock(string titleKey, string title, string textKey, string text, string? returnUrl)
        {
            var titleDefault = SiteContentDefaults.Items.FirstOrDefault(item => item.Key == titleKey);
            var textDefault = SiteContentDefaults.Items.FirstOrDefault(item => item.Key == textKey);

            if (titleDefault == null || textDefault == null)
            {
                return NotFound();
            }

            await SaveContentAsync(titleDefault, title);
            await SaveContentAsync(textDefault, text);
            await _context.SaveChangesAsync();

            if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
            {
                return LocalRedirect(returnUrl);
            }

            return RedirectToAction("Index", "Home");
        }

        private async Task EnsureDefaultContentAsync()
        {
            var existingKeys = await _context.SiteContents
                .Select(c => c.Key)
                .ToListAsync();

            var missingItems = SiteContentDefaults.Items
                .Where(item => !existingKeys.Contains(item.Key))
                .Select(item => new SiteContent
                {
                    Key = item.Key,
                    Label = item.Label,
                    Text = item.Text,
                    SortOrder = item.SortOrder
                })
                .ToList();

            if (missingItems.Any())
            {
                _context.SiteContents.AddRange(missingItems);
                await _context.SaveChangesAsync();
            }
        }

        private async Task SaveContentAsync(SiteContent defaultItem, string text)
        {
            var content = await _context.SiteContents.FirstOrDefaultAsync(item => item.Key == defaultItem.Key);
            if (content == null)
            {
                content = new SiteContent
                {
                    Key = defaultItem.Key,
                    Label = defaultItem.Label,
                    SortOrder = defaultItem.SortOrder
                };
                _context.SiteContents.Add(content);
            }

            content.Text = text;
        }
    }
}
