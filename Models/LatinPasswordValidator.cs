using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Identity;

namespace DoctorApp.Models
{
    public class LatinPasswordValidator : IPasswordValidator<ApplicationUser>
    {
        private static readonly Regex LatinPasswordRegex = new(@"^[\x21-\x7E]+$", RegexOptions.Compiled);

        public Task<IdentityResult> ValidateAsync(UserManager<ApplicationUser> manager, ApplicationUser user, string? password)
        {
            if (string.IsNullOrWhiteSpace(password) || !LatinPasswordRegex.IsMatch(password))
            {
                var error = new IdentityError
                {
                    Code = "PasswordRequiresLatinCharacters",
                    Description = "Пароль повинен містити лише латинські літери, цифри та символи без кирилиці."
                };

                return Task.FromResult(IdentityResult.Failed(error));
            }

            return Task.FromResult(IdentityResult.Success);
        }
    }
}
