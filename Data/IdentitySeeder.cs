using DoctorApp.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace DoctorApp.Data
{
    public static class IdentitySeeder
    {
        public const string DefaultAdminEmail = "admin@doctorapp.local";
        public const string DefaultAdminPassword = "Admin123!";

        public static async Task SeedAsync(IServiceProvider services)
        {
            using var scope = services.CreateScope();
            var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

            string[] roles =
            {
                UserRoles.Administrator,
                UserRoles.Doctor,
                UserRoles.Patient
            };

            foreach (var role in roles)
            {
                if (!await roleManager.RoleExistsAsync(role))
                {
                    await roleManager.CreateAsync(new IdentityRole(role));
                }
            }

            var admin = await userManager.FindByEmailAsync(DefaultAdminEmail);
            if (admin == null)
            {
                admin = new ApplicationUser
                {
                    UserName = DefaultAdminEmail,
                    Email = DefaultAdminEmail,
                    LastName = "Головний",
                    FirstName = "Адміністратор"
                };

                var result = await userManager.CreateAsync(admin, DefaultAdminPassword);
                if (!result.Succeeded)
                {
                    throw new InvalidOperationException("Не вдалося створити початкового адміністратора.");
                }
            }
            else
            {
                admin.LastName = "Головний";
                admin.FirstName = "Адміністратор";
                admin.MiddleName = null;
                await userManager.UpdateAsync(admin);
            }

            if (!await userManager.IsInRoleAsync(admin, UserRoles.Administrator))
            {
                await userManager.AddToRoleAsync(admin, UserRoles.Administrator);
            }

            await SeedServiceCategoriesAsync(context);
        }

        private static async Task SeedServiceCategoriesAsync(ApplicationDbContext context)
        {
            if (await context.ServiceCategories.AnyAsync())
            {
                return;
            }

            var categories = new[]
            {
                new ServiceCategory { Name = "Терапія", Description = "Первинні консультації, профілактичні огляди та загальна медична допомога." },
                new ServiceCategory { Name = "Кардіологія", Description = "Консультації кардіолога, ЕКГ та контроль стану серцево-судинної системи." },
                new ServiceCategory { Name = "Неврологія", Description = "Огляд і консультації щодо захворювань нервової системи." },
                new ServiceCategory { Name = "Діагностика", Description = "Інструментальні та лабораторні дослідження для уточнення діагнозу." },
                new ServiceCategory { Name = "Стоматологія", Description = "Консультації, профілактика та лікування зубів і ротової порожнини." }
            };

            context.ServiceCategories.AddRange(categories);
            await context.SaveChangesAsync();
        }
    }
}
