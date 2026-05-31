using System.ComponentModel.DataAnnotations;
using DoctorApp.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace DoctorApp.Areas.Identity.Pages.Account
{
    public class RegisterModel : PageModel
    {
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly UserManager<ApplicationUser> _userManager;

        public RegisterModel(
            UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager)
        {
            _userManager = userManager;
            _signInManager = signInManager;
        }

        [BindProperty]
        public InputModel Input { get; set; } = new();

        public IList<AuthenticationScheme> ExternalLogins { get; set; } = new List<AuthenticationScheme>();

        public string? ReturnUrl { get; set; }

        public class InputModel
        {
            [Required(ErrorMessage = "Вкажіть прізвище")]
            [MaxLength(80)]
            [Display(Name = "Прізвище")]
            public string LastName { get; set; } = string.Empty;

            [Required(ErrorMessage = "Вкажіть ім'я")]
            [MaxLength(80)]
            [Display(Name = "Ім'я")]
            public string FirstName { get; set; } = string.Empty;

            [MaxLength(80)]
            [Display(Name = "По батькові")]
            public string? MiddleName { get; set; }

            [Required(ErrorMessage = "Вкажіть електронну пошту")]
            [EmailAddress(ErrorMessage = "Некоректна електронна пошта")]
            [Display(Name = "Електронна пошта")]
            public string Email { get; set; } = string.Empty;

            [Required(ErrorMessage = "Вкажіть номер телефону")]
            [RegularExpression(@"^\+380\s\(\d{2}\)\s\d{3}-\d{2}-\d{2}$", ErrorMessage = "Вкажіть номер у форматі +380 (XX) XXX-XX-XX")]
            [Display(Name = "Телефон")]
            public string PhoneNumber { get; set; } = string.Empty;

            [DataType(DataType.Date)]
            [Display(Name = "Дата народження")]
            public DateTime? BirthDate { get; set; }

            [MaxLength(250)]
            [Display(Name = "Адреса")]
            public string? Address { get; set; }

            [Required(ErrorMessage = "Вкажіть пароль")]
            [StringLength(100, ErrorMessage = "Пароль повинен містити від {2} до {1} символів.", MinimumLength = 6)]
            [DataType(DataType.Password)]
            [Display(Name = "Пароль")]
            public string Password { get; set; } = string.Empty;

            [DataType(DataType.Password)]
            [Display(Name = "Підтвердження пароля")]
            [Compare("Password", ErrorMessage = "Пароль і підтвердження пароля не збігаються.")]
            public string ConfirmPassword { get; set; } = string.Empty;
        }

        public async Task OnGetAsync(string? returnUrl = null)
        {
            ReturnUrl = returnUrl;
            ExternalLogins = (await _signInManager.GetExternalAuthenticationSchemesAsync()).ToList();
        }

        public async Task<IActionResult> OnPostAsync(string? returnUrl = null)
        {
            returnUrl ??= Url.Content("~/");
            ExternalLogins = (await _signInManager.GetExternalAuthenticationSchemesAsync()).ToList();

            if (!ModelState.IsValid)
            {
                return Page();
            }

            var user = new ApplicationUser
            {
                UserName = Input.Email,
                Email = Input.Email,
                PhoneNumber = Input.PhoneNumber,
                LastName = Input.LastName,
                FirstName = Input.FirstName,
                MiddleName = Input.MiddleName,
                BirthDate = Input.BirthDate,
                Address = Input.Address
            };

            var result = await _userManager.CreateAsync(user, Input.Password);
            if (result.Succeeded)
            {
                await _userManager.AddToRoleAsync(user, UserRoles.Patient);
                await _signInManager.SignInAsync(user, isPersistent: false);
                return LocalRedirect(returnUrl);
            }

            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(string.Empty, TranslateIdentityError(error));
            }

            return Page();
        }

        public static string TranslateIdentityError(IdentityError error)
        {
            return error.Code switch
            {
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
