using DoctorApp.Data;
using DoctorApp.Models;
using Microsoft.EntityFrameworkCore;

namespace DoctorApp.Controllers
{
    public static class SiteContentHelper
    {
        public static async Task<string> GetTextAsync(ApplicationDbContext context, string key)
        {
            return await context.SiteContents
                .Where(c => c.Key == key)
                .Select(c => c.Text)
                .FirstOrDefaultAsync()
                ?? SiteContentDefaults.GetText(key);
        }

        public static async Task<Dictionary<string, string>> GetTextsAsync(ApplicationDbContext context, params string[] keys)
        {
            var texts = await context.SiteContents
                .Where(c => keys.Contains(c.Key))
                .ToDictionaryAsync(c => c.Key, c => c.Text);

            foreach (var key in keys)
            {
                if (!texts.ContainsKey(key))
                {
                    texts[key] = SiteContentDefaults.GetText(key);
                }
            }

            return texts;
        }
    }
}
