using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.UI.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Logging;
using POS.Models;

namespace POS.Areas.Identity.Pages.Account
{
    public class RegisterModel : PageModel
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IUserStore<ApplicationUser> _userStore;
        private readonly IUserEmailStore<ApplicationUser> _emailStore;
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly RoleManager<IdentityRole> _roleManager;
        private readonly ILogger<RegisterModel> _logger;
        private readonly IEmailSender _emailSender;
        private readonly IWebHostEnvironment _webHostEnvironment;

        // Maximum file size set to 1MB (in bytes)
        private const long MaxFileSize = 1048576;

        public RegisterModel(
            UserManager<ApplicationUser> userManager,
            IUserStore<ApplicationUser> userStore,
            SignInManager<ApplicationUser> signInManager,
            RoleManager<IdentityRole> roleManager,
            ILogger<RegisterModel> logger,
            IEmailSender emailSender,
            IWebHostEnvironment webHostEnvironment)
        {
            _userManager = userManager;
            _userStore = userStore;
            _emailStore = GetEmailStore();
            _signInManager = signInManager;
            _roleManager = roleManager;
            _logger = logger;
            _emailSender = emailSender;
            _webHostEnvironment = webHostEnvironment;
        }

        [BindProperty]
        public InputModel Input { get; set; }

        public string ReturnUrl { get; set; }

        /// <summary>
        /// List of all available roles (used to populate the single-select).
        /// </summary>
        public List<SelectListItem> AllRoles { get; set; } = new List<SelectListItem>();

        public IList<AuthenticationScheme> ExternalLogins { get; set; }

        public class InputModel
        {
            public string? Id { get; set; } // For edit mode

            [Required]
            [Display(Name = "First Name")]
            public string FirstName { get; set; }

            [Required]
            [Display(Name = "Last Name")]
            public string LastName { get; set; }

            [Required]
            [EmailAddress]
            [Display(Name = "Email")]
            public string Email { get; set; }

            [Required]
            [Display(Name = "Mobile Number")]
            public string MobileNumber { get; set; }

            // New Guarantor fields
            [Required]
            [Display(Name = "Guarantor Name")]
            public string GuarantorName { get; set; }

            [Required]
            [Display(Name = "Guarantor Phone Number")]
            public string GuarantorPhoneNumber { get; set; }

            [Required]
            [Display(Name = "Guarantor Address")]
            public string GuarantorAddress { get; set; }

            [Required]
            [Display(Name = "Guarantor ID Card")]
            public string GuarantorIDCARD { get; set; }

            // These properties hold the image path URL to be saved in the database.
            [Display(Name = "ID Card Image URL")]
            public string? IDCardUrl { get; set; } = "~/images/products/default.jpg";

            [Display(Name = "Profile Image URL")]
            public string? ImageUrl { get; set; } = "~/images/products/default.jpg";

            // File uploads
            [Display(Name = "Upload Profile Image")]
            public IFormFile ProfileImageFile { get; set; }

            [Display(Name = "Upload Guarantor ID Card Image")]
            public IFormFile IDCardImageFile { get; set; }

            [Required]
            [StringLength(100,
                ErrorMessage = "The {0} must be at least {2} and at max {1} characters long.",
                MinimumLength = 6)]
            [DataType(DataType.Password)]
            [Display(Name = "Password")]
            public string Password { get; set; }

            [DataType(DataType.Password)]
            [Display(Name = "Confirm password")]
            [Compare("Password", ErrorMessage = "The password and confirmation password do not match.")]
            public string ConfirmPassword { get; set; }

            /// <summary>
            /// The single selected role name.
            /// </summary>
            [Display(Name = "Role")]
            public string SelectedRole { get; set; }
        }

        public async Task<IActionResult> OnGetAsync(string userId = null, string returnUrl = null)
        {
            ReturnUrl = returnUrl;
            ExternalLogins = (await _signInManager.GetExternalAuthenticationSchemesAsync()).ToList();

            // 1. Retrieve all roles for the single-select
            AllRoles = _roleManager.Roles
                .Select(r => new SelectListItem { Value = r.Name, Text = r.Name })
                .ToList();

            if (!string.IsNullOrEmpty(userId))
            {
                // Edit mode: Fetch the existing user
                var user = await _userManager.FindByIdAsync(userId);
                if (user == null)
                {
                    TempData["ErrorMessage"] = "User not found.";
                    return RedirectToPage("/Account/RegisterList");
                }

                // Fetch the roles this user is currently in
                var userRoles = await _userManager.GetRolesAsync(user);
                var currentRole = userRoles.FirstOrDefault();
                // Because we only want a single role, we just grab the first (if it exists)

                // Pre-fill the input model with user details, including guarantor info and image URLs.
                Input = new InputModel
                {
                    Id = user.Id,
                    FirstName = user.FirstName,
                    LastName = user.LastName,
                    Email = user.Email,
                    MobileNumber = user.MobileNumber,
                    ImageUrl = user.ImageUrl,
                    GuarantorName = user.GuarantorName,
                    GuarantorPhoneNumber = user.GuarantorPhoneNumber,
                    GuarantorAddress = user.GuarantorAddress,
                    GuarantorIDCARD = user.GuarantorIDCARD,
                    IDCardUrl = user.IDCardUrl,
                    // In edit mode, we won't display the existing password; user can set a new one if they want
                    Password = string.Empty,
                    ConfirmPassword = string.Empty,
                    SelectedRole = currentRole
                };
            }
            else
            {
                // New registration
                Input = new InputModel();
            }

            return Page();
        }

        public async Task<IActionResult> OnPostAsync(string returnUrl = null)
        {
            returnUrl ??= Url.Content("~/");
            ExternalLogins = (await _signInManager.GetExternalAuthenticationSchemesAsync()).ToList();

            // Because we added a route parameter named 'returnUrl', we should ensure no conflict:
            if (ModelState.ContainsKey("returnUrl"))
            {
                ModelState["returnUrl"].ValidationState = Microsoft.AspNetCore.Mvc.ModelBinding.ModelValidationState.Valid;
            }

            // Validate file sizes (server-side)
            if (Input.ProfileImageFile != null && Input.ProfileImageFile.Length > MaxFileSize)
            {
                ModelState.AddModelError("Input.ProfileImageFile", "Profile image must be 1MB or less.");
            }
            if (Input.IDCardImageFile != null && Input.IDCardImageFile.Length > MaxFileSize)
            {
                ModelState.AddModelError("Input.IDCardImageFile", "ID Card image must be 1MB or less.");
            }

            if (!ModelState.IsValid)
            {
                TempData["ErrorMessage"] = "There was an error validating your input.";

                // Reload the roles into AllRoles or they won't appear when returning to the page
                AllRoles = _roleManager.Roles
                    .Select(r => new SelectListItem { Value = r.Name, Text = r.Name })
                    .ToList();

                return Page();
            }

            // CREATE NEW USER
            if (string.IsNullOrEmpty(Input.Id))
            {
                var newUser = CreateUser();

                await _userStore.SetUserNameAsync(newUser, Input.Email, CancellationToken.None);
                await _emailStore.SetEmailAsync(newUser, Input.Email, CancellationToken.None);

                // Set user details
                newUser.FirstName = Input.FirstName;
                newUser.LastName = Input.LastName;
                newUser.MobileNumber = Input.MobileNumber;
                newUser.EmailConfirmed = true; // Confirm email by default

                // Guarantor fields
                newUser.GuarantorName = Input.GuarantorName;
                newUser.GuarantorPhoneNumber = Input.GuarantorPhoneNumber;
                newUser.GuarantorAddress = Input.GuarantorAddress;
                newUser.GuarantorIDCARD = Input.GuarantorIDCARD;

                // Profile Image
                if (Input.ProfileImageFile != null)
                {
                    newUser.ImageUrl = await ProcessUploadedFile(Input.ProfileImageFile, "users");
                }
                else
                {
                    newUser.ImageUrl = "~/images/products/default.jpg";
                }

                // ID Card Image
                if (Input.IDCardImageFile != null)
                {
                    newUser.IDCardUrl = await ProcessUploadedFile(Input.IDCardImageFile, "users");
                }
                else
                {
                    newUser.IDCardUrl = "~/images/products/default.jpg";
                }

                // Create user with password
                var createResult = await _userManager.CreateAsync(newUser, Input.Password);
                if (createResult.Succeeded)
                {
                    _logger.LogInformation("User created a new account with password.");

                    // Assign the single role (if provided)
                    if (!string.IsNullOrEmpty(Input.SelectedRole))
                    {
                        await _userManager.AddToRoleAsync(newUser, Input.SelectedRole);
                    }

                    TempData["success"] = "User registered successfully.";
                    return RedirectToPage("/Account/RegisterList");
                }
                else
                {
                    foreach (var error in createResult.Errors)
                    {
                        ModelState.AddModelError(string.Empty, error.Description);
                        TempData["ErrorMessage"] = error.Description;
                    }

                    // Reload the role list
                    AllRoles = _roleManager.Roles
                        .Select(r => new SelectListItem { Value = r.Name, Text = r.Name })
                        .ToList();

                    return Page();
                }
            }
            else
            {
                // EDIT EXISTING USER
                var existingUser = await _userManager.FindByIdAsync(Input.Id);
                if (existingUser == null)
                {
                    TempData["ErrorMessage"] = "User not found.";
                    return RedirectToPage("/Account/RegisterList");
                }

                // Update basic fields
                existingUser.FirstName = Input.FirstName;
                existingUser.LastName = Input.LastName;
                existingUser.MobileNumber = Input.MobileNumber;
                existingUser.Email = Input.Email;

                // Guarantor
                existingUser.GuarantorName = Input.GuarantorName;
                existingUser.GuarantorPhoneNumber = Input.GuarantorPhoneNumber;
                existingUser.GuarantorAddress = Input.GuarantorAddress;
                existingUser.GuarantorIDCARD = Input.GuarantorIDCARD;

                // Profile Image: replace if a new file is provided
                if (Input.ProfileImageFile != null)
                {
                    // Remove old image if it's not the default one.
                    DeleteExistingFile(existingUser.ImageUrl);
                    existingUser.ImageUrl = await ProcessUploadedFile(Input.ProfileImageFile, "users");
                }

                // ID Card Image: replace if a new file is provided
                if (Input.IDCardImageFile != null)
                {
                    // Remove old image if it's not the default one.
                    DeleteExistingFile(existingUser.IDCardUrl);
                    existingUser.IDCardUrl = await ProcessUploadedFile(Input.IDCardImageFile, "users");
                }

                // Update user record
                var updateResult = await _userManager.UpdateAsync(existingUser);
                if (!updateResult.Succeeded)
                {
                    foreach (var error in updateResult.Errors)
                    {
                        ModelState.AddModelError(string.Empty, error.Description);
                        TempData["ErrorMessage"] = error.Description;
                    }

                    // Reload the role list
                    AllRoles = _roleManager.Roles
                        .Select(r => new SelectListItem { Value = r.Name, Text = r.Name })
                        .ToList();

                    return Page();
                }

                // If password fields are set, update password
                if (!string.IsNullOrEmpty(Input.Password))
                {
                    // Remove old password if it exists
                    var removePasswordResult = await _userManager.RemovePasswordAsync(existingUser);
                    if (!removePasswordResult.Succeeded)
                    {
                        foreach (var error in removePasswordResult.Errors)
                        {
                            ModelState.AddModelError(string.Empty, error.Description);
                            TempData["ErrorMessage"] = error.Description;
                        }

                        // Reload roles if returning to page
                        AllRoles = _roleManager.Roles
                            .Select(r => new SelectListItem { Value = r.Name, Text = r.Name })
                            .ToList();

                        return Page();
                    }

                    // Add the new password
                    var addPasswordResult = await _userManager.AddPasswordAsync(existingUser, Input.Password);
                    if (!addPasswordResult.Succeeded)
                    {
                        foreach (var error in addPasswordResult.Errors)
                        {
                            ModelState.AddModelError(string.Empty, error.Description);
                            TempData["ErrorMessage"] = error.Description;
                        }

                        // Reload roles if returning to page
                        AllRoles = _roleManager.Roles
                            .Select(r => new SelectListItem { Value = r.Name, Text = r.Name })
                            .ToList();

                        return Page();
                    }
                }

                // Update the single role: remove all existing roles, then add the chosen one
                var existingUserRoles = await _userManager.GetRolesAsync(existingUser);
                if (existingUserRoles.Any())
                {
                    await _userManager.RemoveFromRolesAsync(existingUser, existingUserRoles);
                }

                if (!string.IsNullOrEmpty(Input.SelectedRole))
                {
                    await _userManager.AddToRoleAsync(existingUser, Input.SelectedRole);
                }

                TempData["success"] = "User updated successfully.";
                return RedirectToPage("/Account/RegisterList");
            }
        }

        /// <summary>
        /// Processes the uploaded file, assigns a unique file name, and saves it to a specified folder under wwwroot.
        /// Returns the relative path of the saved file.
        /// </summary>
        private async Task<string> ProcessUploadedFile(IFormFile file, string subFolder)
        {
            // Generate a unique file name
            string uniqueFileName = Guid.NewGuid().ToString() + Path.GetExtension(file.FileName);

            // Build the uploads folder path (e.g. wwwroot/images/users)
            string uploadsFolder = Path.Combine(_webHostEnvironment.WebRootPath, "images", subFolder);

            // Ensure the folder exists
            Directory.CreateDirectory(uploadsFolder);

            // Build the full file path
            string filePath = Path.Combine(uploadsFolder, uniqueFileName);

            // Save the file
            using (var fileStream = new FileStream(filePath, FileMode.Create))
            {
                await file.CopyToAsync(fileStream);
            }

            // Return the relative path to be saved in the database
            return $"~/images/{subFolder}/{uniqueFileName}";
        }

        /// <summary>
        /// Deletes the file at the given relative path if it exists and is not the default image.
        /// </summary>
        private void DeleteExistingFile(string fileUrl)
        {
            // Do not delete if it is the default image or empty
            if (string.IsNullOrEmpty(fileUrl) || fileUrl.Contains("default.jpg"))
                return;

            // Convert the relative path (e.g. "~/images/users/filename.jpg") to an absolute path.
            string relativePath = fileUrl.Replace("~", string.Empty).TrimStart('/');
            string absolutePath = Path.Combine(_webHostEnvironment.WebRootPath, relativePath);

            if (System.IO.File.Exists(absolutePath))
            {
                System.IO.File.Delete(absolutePath);
            }
        }

        private ApplicationUser CreateUser()
        {
            try
            {
                return Activator.CreateInstance<ApplicationUser>();
            }
            catch
            {
                throw new InvalidOperationException($"Can't create an instance of '{nameof(ApplicationUser)}'. " +
                    $"Ensure that '{nameof(ApplicationUser)}' is not an abstract class and has a parameterless constructor, or alternatively " +
                    $"override the register page in /Areas/Identity/Pages/Account/Register.cshtml");
            }
        }

        private IUserEmailStore<ApplicationUser> GetEmailStore()
        {
            if (!_userManager.SupportsUserEmail)
            {
                throw new NotSupportedException("The default Identity UI requires a user store with email support.");
            }
            return (IUserEmailStore<ApplicationUser>)_userStore;
        }
    }
}
