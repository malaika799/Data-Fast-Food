using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using POS.Data;
using POS.Models;
using POS.ViewModels;

namespace POS.Controllers
{
    [Authorize]
    public class UsersController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly RoleManager<IdentityRole> _roleManager;
        private readonly IWebHostEnvironment _env;
        /* ───── Constants ───── */
        private const long MaxFileSize = 1_048_576; // 1 MB
        private const string DefaultImageVirtual = "~/images/products/default.jpg";
        private const string UploadFolderVirtual = "~/images/users";        // will map to wwwroot/images/users

        public UsersController(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager,
            RoleManager<IdentityRole> roleManager,
            IWebHostEnvironment env)
        {
            _context = context;
            _userManager = userManager;
            _roleManager = roleManager;
            _env = env;
        }

        /* ───── Utilities ───── */
        private bool IsDefaultImage(string? virtualPath) =>
            string.IsNullOrEmpty(virtualPath) ||
            virtualPath.Equals(DefaultImageVirtual, StringComparison.OrdinalIgnoreCase);

        // ───────────────── Index ─────────────────
        public IActionResult Index() => View();


        // ───────────────── DataTable Ajax ─────────────────
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> GetUserList()
        {
            var draw = Request.Form["draw"].FirstOrDefault();
            int start = Convert.ToInt32(Request.Form["start"].FirstOrDefault() ?? "0");
            int length = Convert.ToInt32(Request.Form["length"].FirstOrDefault() ?? "10");
            var sortIdx = Request.Form["order[0][column]"].FirstOrDefault();
            var sortDir = Request.Form["order[0][dir]"].FirstOrDefault();
            var search = Request.Form["search[value]"].FirstOrDefault()?.Trim();

            IQueryable<ApplicationUser> query = _context.Users;

            if (!string.IsNullOrWhiteSpace(search))
            {
                query = query.Where(u =>
                    EF.Functions.Like(u.FirstName, $"%{search}%") ||
                    EF.Functions.Like(u.LastName, $"%{search}%") ||
                    EF.Functions.Like(u.Email, $"%{search}%") ||
                    EF.Functions.Like(u.MobileNumber, $"%{search}%"));
            }

            int recordsFiltered = await query.CountAsync();

            string column = sortIdx switch
            {
                "0" => nameof(ApplicationUser.FirstName),
                "1" => nameof(ApplicationUser.LastName),
                "2" => nameof(ApplicationUser.Email),
                "3" => nameof(ApplicationUser.MobileNumber),
                _ => nameof(ApplicationUser.FirstName)
            };

            query = sortDir == "asc"
                ? query.OrderBy(u => EF.Property<object>(u, column))
                : query.OrderByDescending(u => EF.Property<object>(u, column));

            var data = await query
                .Skip(start)
                .Take(length)
                .Select(u => new
                {
                    u.Id,
                    u.FirstName,
                    u.LastName,
                    u.Email,
                    u.MobileNumber
                })
                .ToListAsync();

            return Json(new
            {
                draw,
                recordsTotal = recordsFiltered,
                recordsFiltered = recordsFiltered,
                data
            });
        }


        // add at class level (near other constants, so it’s easy to tweak)
        private const string AdminRoleName = "Admin";

        // ───────────────── Delete ─────────────────
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteUser(string userId)
        {
            if (string.IsNullOrEmpty(userId))
                return Json(new { success = false, message = "Invalid user id." });

            /* 1️⃣  Load the user being targeted */
            var user = await _userManager.FindByIdAsync(userId);
            if (user == null)
                return Json(new { success = false, message = "User not found." });

            /* 2️⃣  Prevent self-deletion */
            if (_userManager.GetUserId(User) == userId)
                return Json(new { success = false, message = "You cannot delete the account you are currently signed in with." });

            /* 3️⃣  Is the target an Admin, and if so, are they the last one? */
            bool isAdmin = await _userManager.IsInRoleAsync(user, AdminRoleName);
            if (isAdmin)
            {
                var adminCount = (await _userManager.GetUsersInRoleAsync(AdminRoleName)).Count;
                if (adminCount <= 1)
                {
                    return Json(new
                    {
                        success = false,
                        message = "Deletion cancelled: at least one admin must remain in the system."
                    });
                }
            }

            /* 4️⃣  Proceed with deletion */
            var result = await _userManager.DeleteAsync(user);
            if (!result.Succeeded)
                return Json(new { success = false, message = string.Join("; ", result.Errors.Select(e => e.Description)) });

            /* 5️⃣  Clean up custom images (default images are left intact) */
            DeletePhysicalFile(user.ImageUrl);
            DeletePhysicalFile(user.IDCardUrl);

            return Json(new { success = true });
        }

        private void DeletePhysicalFile(string? virtualPath)
        {
            if (IsDefaultImage(virtualPath)) return;          // keep default
            string physical = Path.Combine(_env.WebRootPath, virtualPath!.TrimStart('~', '/').Replace('/', Path.DirectorySeparatorChar));
            if (System.IO.File.Exists(physical)) System.IO.File.Delete(physical);
        }


        private async Task<string> SaveFileAsync(IFormFile file)
        {
            string uploadsRoot = Path.Combine(_env.WebRootPath, "images", "users");
            Directory.CreateDirectory(uploadsRoot);

            string fileName = $"{Guid.NewGuid()}{Path.GetExtension(file.FileName)}";
            string filePath = Path.Combine(uploadsRoot, fileName);

            await using var fs = new FileStream(filePath, FileMode.Create);
            await file.CopyToAsync(fs);

            return $"{UploadFolderVirtual}/{fileName}";
        }


        /* ───── Upsert GET ───── */
        [HttpGet]
        public async Task<IActionResult> Upsert(string? id)
        {
            var vm = new UserViewModel
            {
                AllRoles = await _roleManager.Roles
                               .Select(r => new SelectListItem(r.Name, r.Name))
                               .ToListAsync()
            };

            if (string.IsNullOrEmpty(id)) return View(vm);

            var user = await _userManager.FindByIdAsync(id);
            if (user == null) return NotFound();

            var roles = await _userManager.GetRolesAsync(user);

            vm.Id = user.Id;
            vm.FirstName = user.FirstName;
            vm.LastName = user.LastName;
            vm.Email = user.Email;
            vm.MobileNumber = user.MobileNumber;
            vm.GuarantorName = user.GuarantorName;
            vm.GuarantorPhoneNumber = user.GuarantorPhoneNumber;
            vm.GuarantorAddress = user.GuarantorAddress;
            vm.GuarantorIDCARD = user.GuarantorIDCARD;
            vm.ImageUrl = user.ImageUrl;
            vm.IDCardUrl = user.IDCardUrl;
            vm.SelectedRole = roles.FirstOrDefault();

            return View(vm);
        }

        /* ───── Upsert POST ───── */
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Upsert(UserViewModel vm)
        {
            vm.AllRoles = await _roleManager.Roles
                            .Select(r => new SelectListItem(r.Name, r.Name))
                            .ToListAsync();

            ValidateFile(vm.ProfileImageFile, nameof(vm.ProfileImageFile));
            ValidateFile(vm.IDCardImageFile, nameof(vm.IDCardImageFile));

            bool isNew = string.IsNullOrEmpty(vm.Id);
            if (isNew) ModelState.Remove(nameof(vm.Id));
            if (isNew && string.IsNullOrWhiteSpace(vm.Password))
                ModelState.AddModelError(nameof(vm.Password), "Password is required.");

            if (!ModelState.IsValid) return View(vm);

            ApplicationUser user;

            /* CREATE ------------------------------------------------------------ */
            if (isNew)
            {
                user = new ApplicationUser
                {
                    UserName = vm.Email,
                    Email = vm.Email,
                    FirstName = vm.FirstName,
                    LastName = vm.LastName,
                    MobileNumber = vm.MobileNumber,
                    GuarantorName = vm.GuarantorName,
                    GuarantorPhoneNumber = vm.GuarantorPhoneNumber,
                    GuarantorAddress = vm.GuarantorAddress,
                    GuarantorIDCARD = vm.GuarantorIDCARD,
                    ImageUrl = vm.ProfileImageFile != null ? await SaveFileAsync(vm.ProfileImageFile)
                                                                        : DefaultImageVirtual,
                    IDCardUrl = vm.IDCardImageFile != null ? await SaveFileAsync(vm.IDCardImageFile)
                                                                        : DefaultImageVirtual
                };

                var create = await _userManager.CreateAsync(user, vm.Password);
                if (!create.Succeeded) { AddErrors(create); return View(vm); }
            }
            /* UPDATE ------------------------------------------------------------ */
            else
            {
                user = await _userManager.FindByIdAsync(vm.Id);
                if (user == null) return NotFound();

                /* password only if provided */
                if (!string.IsNullOrWhiteSpace(vm.Password))
                {
                    var token = await _userManager.GeneratePasswordResetTokenAsync(user);
                    var reset = await _userManager.ResetPasswordAsync(user, token, vm.Password);
                    if (!reset.Succeeded) { AddErrors(reset); return View(vm); }
                }

                user.FirstName = vm.FirstName;
                user.LastName = vm.LastName;
                user.MobileNumber = vm.MobileNumber;
                user.GuarantorName = vm.GuarantorName;
                user.GuarantorPhoneNumber = vm.GuarantorPhoneNumber;
                user.GuarantorAddress = vm.GuarantorAddress;
                user.GuarantorIDCARD = vm.GuarantorIDCARD;

                if (vm.ProfileImageFile != null)
                {
                    DeletePhysicalFile(user.ImageUrl);
                    user.ImageUrl = await SaveFileAsync(vm.ProfileImageFile);
                }

                if (vm.IDCardImageFile != null)
                {
                    DeletePhysicalFile(user.IDCardUrl);
                    user.IDCardUrl = await SaveFileAsync(vm.IDCardImageFile);
                }

                var update = await _userManager.UpdateAsync(user);
                if (!update.Succeeded) { AddErrors(update); return View(vm); }
            }

            /* ROLES ------------------------------------------------------------- */
            var currentRoles = await _userManager.GetRolesAsync(user);
            if (currentRoles.Any()) await _userManager.RemoveFromRolesAsync(user, currentRoles);
            if (!string.IsNullOrEmpty(vm.SelectedRole))
                await _userManager.AddToRoleAsync(user, vm.SelectedRole);

            TempData["success"] = isNew ? "User created successfully." : "User updated successfully.";
            return RedirectToAction(nameof(Index));
        }

        // ───────────────── Helpers ─────────────────
        private void ValidateFile(IFormFile file, string key)
        {
            if (file != null && file.Length > MaxFileSize)
                ModelState.AddModelError(key, "Maximum file size is 1 MB.");
        }

        private async Task<string> SaveFileAsync(IFormFile file, string folder)
        {
            string uploadsRoot = Path.Combine(_env.WebRootPath, "images", folder);
            Directory.CreateDirectory(uploadsRoot);

            string fileName = $"{Guid.NewGuid()}{Path.GetExtension(file.FileName)}";
            string filePath = Path.Combine(uploadsRoot, fileName);

            await using var fs = new FileStream(filePath, FileMode.Create);
            await file.CopyToAsync(fs);

            return $"~/images/{folder}/{fileName}";
        }

        private void AddErrors(IdentityResult result)
        {
            foreach (var e in result.Errors)
                ModelState.AddModelError(string.Empty, e.Description);
        }

        // ───────────────── Detail (read-only view) ─────────────────
        [HttpGet]
        public async Task<IActionResult> Detail(string id)
        {
            if (string.IsNullOrWhiteSpace(id))
                return BadRequest("Id is required.");

            /* 1️⃣  Fetch the user (read-only) */
            var user = await _userManager.Users
                                         .AsNoTracking()
                                         .FirstOrDefaultAsync(u => u.Id == id);

            if (user == null) return NotFound();

            /* 2️⃣  Load primary role (first or default) */
            var roles = await _userManager.GetRolesAsync(user);

            /* 3️⃣  Map to the existing view-model */
            var vm = new UserViewModel
            {
                Id = user.Id,
                FirstName = user.FirstName,
                LastName = user.LastName,
                Email = user.Email,
                MobileNumber = user.MobileNumber,
                GuarantorName = user.GuarantorName,
                GuarantorPhoneNumber = user.GuarantorPhoneNumber,
                GuarantorAddress = user.GuarantorAddress,
                GuarantorIDCARD = user.GuarantorIDCARD,
                ImageUrl = user.ImageUrl,
                IDCardUrl = user.IDCardUrl,
                SelectedRole = roles.FirstOrDefault()
            };

            /* 4️⃣  Render the beautiful Detail view */
            return View(vm);
        }

    }
}
