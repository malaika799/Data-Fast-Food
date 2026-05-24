// Copyright (c) DYNSOF
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using POS.Models;

namespace POS.Areas.Identity.Pages.Account
{
    [AllowAnonymous]
    public class LoginModel : PageModel
    {
        /* ──────────────────── DI ──────────────────── */
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly ILogger<LoginModel>            _logger;

        public LoginModel(SignInManager<ApplicationUser> signInManager,
                          ILogger<LoginModel>            logger)
        {
            _signInManager = signInManager;
            _logger        = logger;
        }

        /* ──────────────────── Props ────────────────── */
        [BindProperty] public InputModel                     Input         { get; set; } = default!;
        public IList<AuthenticationScheme>                   ExternalLogins { get; set; } = new List<AuthenticationScheme>();
        public string                                        ReturnUrl      { get; set; } = "/";
        [TempData] public string?                            ErrorMessage   { get; set; }

        /* ──────────────────── View-Model ───────────── */
        public class InputModel
        {
            [Required, EmailAddress]          public string  Email       { get; set; } = default!;
            [Required, DataType(DataType.Password)]
                                              public string  Password    { get; set; } = default!;
            [Display(Name = "Remember me?")]  public bool    RememberMe  { get; set; }
        }

        /* ──────────────────── Helpers ─────────────── */
        private string Slug => RouteData.Values.TryGetValue("slug", out var v) ? v?.ToString() ?? string.Empty : string.Empty;
        private string DefaultReturnUrl => string.IsNullOrEmpty(Slug) ? Url.Content("~/") : $"/{Slug}";

        /* ──────────────────── GET ─────────────────── */
        public async Task OnGetAsync(string? returnUrl = null)
        {
            if (!string.IsNullOrEmpty(ErrorMessage))
                ModelState.AddModelError(string.Empty, ErrorMessage);

            ReturnUrl = string.IsNullOrEmpty(returnUrl) ? DefaultReturnUrl : returnUrl;

            await HttpContext.SignOutAsync(IdentityConstants.ExternalScheme);
            ExternalLogins = (await _signInManager.GetExternalAuthenticationSchemesAsync()).ToList();
        }

        /* ──────────────────── POST ────────────────── */
        public async Task<IActionResult> OnPostAsync(string? returnUrl = null)
        {
            ReturnUrl = DefaultReturnUrl;
            ExternalLogins = (await _signInManager.GetExternalAuthenticationSchemesAsync()).ToList();

            if (!ModelState.IsValid) return Page();

            var result = await _signInManager.PasswordSignInAsync(
                             Input.Email, Input.Password, Input.RememberMe, lockoutOnFailure: false);

            if (result.Succeeded)
            {
                _logger.LogInformation("User logged in.");
                return LocalRedirect(ReturnUrl);
            }

            if (result.RequiresTwoFactor)
                return RedirectToPage("./LoginWith2fa",
                    new { ReturnUrl = ReturnUrl, RememberMe = Input.RememberMe });

            if (result.IsLockedOut)
            {
                _logger.LogWarning("User account locked out.");
                return RedirectToPage("./Lockout");
            }

            ModelState.AddModelError(string.Empty, "Invalid login attempt.");
            return Page();
        }
    }
}
