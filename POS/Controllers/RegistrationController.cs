using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using POS.Data;
using POS.Models;
using POS.Services;

namespace POS.Controllers
{
    
    [AllowAnonymous]
    public class RegistrationController : Controller
    {
        private readonly MasterDbContext _master;
        private readonly IConfiguration _cfg;
        private readonly RoleManager<IdentityRole> _roleManager;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IRolePermissionService _rolePermSvc;
        private readonly IPasswordHasher<ApplicationUser> _passwordHasher;
        public RegistrationController(MasterDbContext master, IConfiguration cfg,RoleManager<IdentityRole> roleManager,UserManager<ApplicationUser> userManager, IRolePermissionService rolePermSvc, IPasswordHasher<ApplicationUser> passwordHasher)
        {
            _master = master;
            _cfg = cfg;
            _roleManager = roleManager;
            _userManager = userManager;
            _rolePermSvc = rolePermSvc;
            _passwordHasher = passwordHasher;
        }

        /* ─────────── INDEX ─────────── */
        public async Task<IActionResult> List() =>
            View(await _master.Tenants.AsNoTracking().ToListAsync());

        /* ── STEP-1 : show form ───────────────────────────────────────────── */
        [HttpGet] public IActionResult Index() => View();

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(TenantRegistrationModel m)
        {
            if (!ModelState.IsValid)
                return View("Index", m);

            var slug = m.Slug.Trim().ToLowerInvariant();
            if (await _master.Tenants.AnyAsync(t => t.Slug == slug))
            {
                ModelState.AddModelError(nameof(m.Slug), "Slug already taken.");
                return View("Index", m);
            }

            // 1) Create the master‐record
            var conn = $"{_cfg.GetConnectionString("TenantTemplate")}{slug}";
            var tenant = new Tenant
            {
                Slug = slug,
                PlanName = m.PlanName,
                PlanStartDate = m.PlanStartDate,
                PlanEndDate = m.PlanEndDate,
                LastPaymentDate = m.LastPaymentDate,
                NumberofStores = m.NumberofStores,
                NumberofWarehouse = m.NumberofWarehouse,
                Numberofusers = m.Numberofusers,
                Trialdays = m.Trialdays,
                AdminEmail = m.AdminEmail,
                Password = m.AdminPassword,
                ConnectionString = conn
            };
            _master.Tenants.Add(tenant);
            await _master.SaveChangesAsync();

            try
            {
                // 2) Migrate & seed the tenant database
                var opts = new DbContextOptionsBuilder<ApplicationDbContext>()
                               .UseSqlServer(conn)
                               .Options;

                using (var db = new ApplicationDbContext(opts))
                {
                    // 2a) Apply EF Migrations
                    await db.Database.MigrateAsync();

                    // 2b) Ensure the "Admin" role exists in AspNetRoles
                    var adminRole = await db.Roles
                        .FirstOrDefaultAsync(r => r.Name == "Admin");
                    if (adminRole == null)
                    {
                        adminRole = new IdentityRole("Admin")
                        {
                            NormalizedName = "ADMIN"
                        };
                        db.Roles.Add(adminRole);
                        await db.SaveChangesAsync();
                    }

                    // 2c) Gather every Permission
                    var perms = await db.Permissions.ToListAsync();

                    // 2d) Wipe & re-seed custom RolePermissions
                    var oldRps = db.RolePermissions
                                   .Where(rp => rp.RoleId == adminRole.Id);
                    db.RolePermissions.RemoveRange(oldRps);

                    var newRps = perms
                        .Select(p => new RolePermission
                        {
                            RoleId = adminRole.Id,
                            PermissionId = p.Id
                        });
                    db.RolePermissions.AddRange(newRps);

                    // 2e) Wipe & re-seed AspNetRoleClaims for "Permission" claims
                    var oldClaims = db.Set<IdentityRoleClaim<string>>()
                                      .Where(c => c.RoleId == adminRole.Id);
                    db.Set<IdentityRoleClaim<string>>().RemoveRange(oldClaims);

                    var newClaims = perms
                        .Select(p => new IdentityRoleClaim<string>
                        {
                            RoleId = adminRole.Id,
                            ClaimType = "Permission",
                            ClaimValue = p.Name
                        });
                    db.Set<IdentityRoleClaim<string>>().AddRange(newClaims);

                    await db.SaveChangesAsync();

                    // 2f) Create the Admin user if missing
                    if (!await db.Users.AnyAsync(u => u.Email == m.AdminEmail))
                    {
                        var admin = new ApplicationUser
                        {
                            FirstName = "Admin",
                            LastName = "User",
                            MobileNumber = "N/A",
                            ImageUrl = "~/images/users/default.jpg",
                            GuarantorName = "N/A",
                            GuarantorAddress = "N/A",
                            GuarantorIDCARD = "N/A",
                            GuarantorPhoneNumber = "N/A",
                            UserName = m.AdminEmail,
                            NormalizedUserName = m.AdminEmail.ToUpperInvariant(),
                            Email = m.AdminEmail,
                            NormalizedEmail = m.AdminEmail.ToUpperInvariant(),
                            EmailConfirmed = true,
                            SecurityStamp = Guid.NewGuid().ToString("D")
                        };
                        admin.PasswordHash = _passwordHasher.HashPassword(admin, m.AdminPassword);

                        db.Users.Add(admin);
                        await db.SaveChangesAsync();

                        db.UserRoles.Add(new IdentityUserRole<string>
                        {
                            UserId = admin.Id,
                            RoleId = adminRole.Id
                        });
                        await db.SaveChangesAsync();
                    }
                }

                // 3) All done → send to ThankYou page
                return RedirectToAction("ThankYou", new
                {
                    slug,
                    email = m.AdminEmail,
                    password = m.AdminPassword
                });
            }
            catch
            {
                // Roll back master‐record if anything fails
                _master.Tenants.Remove(tenant);
                await _master.SaveChangesAsync();

                ModelState.AddModelError("", "Registration failed. Please try again.");
                return View("Index", m);
            }
        }


        //// STEP 2: Handle form POST
        //[HttpPost]
        //[ValidateAntiForgeryToken]
        //public async Task<IActionResult> Register(TenantRegistrationModel m)
        //{
        //    if (!ModelState.IsValid)
        //        return View("Index", m);

        //    string slug = m.Slug.Trim().ToLowerInvariant();

        //    // Duplicate‐slug check
        //    if (await _master.Tenants.AnyAsync(t => t.Slug == slug))
        //    {
        //        ModelState.AddModelError(nameof(m.Slug), "Slug already taken.");
        //        return View("Index", m);
        //    }

        //    // Build tenant connection string
        //    string conn = $"{_cfg.GetConnectionString("TenantTemplate")}{slug}";

        //    var tenant = new Tenant
        //    {
        //        Slug = slug,
        //        PlanName = m.PlanName,
        //        PlanStartDate = m.PlanStartDate,
        //        PlanEndDate = m.PlanEndDate,
        //        LastPaymentDate = m.LastPaymentDate,
        //        NumberofStores = m.NumberofStores,
        //        NumberofWarehouse = m.NumberofWarehouse,
        //        Numberofusers = m.Numberofusers,
        //        Trialdays = m.Trialdays,
        //        AdminEmail = m.AdminEmail,
        //        Password = m.AdminPassword,
        //        ConnectionString = conn
        //    };

        //    // Save master record
        //    _master.Tenants.Add(tenant);
        //    await _master.SaveChangesAsync();

        //    // Migrate & seed per‐tenant DB
        //    try
        //    {
        //        var opts = new DbContextOptionsBuilder<ApplicationDbContext>()
        //                   .UseSqlServer(conn)
        //                   .Options;

        //        using (var db = new ApplicationDbContext(opts))
        //            await db.Database.MigrateAsync();

        //        using (var db = new ApplicationDbContext(opts))
        //        {
        //            // Ensure Admin role
        //            var role = await db.Roles.FirstOrDefaultAsync(r => r.Name == "Admin");
        //            if (role == null)
        //            {
        //                role = new IdentityRole("Admin") { NormalizedName = "ADMIN" };
        //                db.Roles.Add(role);
        //                await db.SaveChangesAsync();
        //            }

        //            // Grant all permissions
        //            var permIds = await db.Permissions.Select(p => p.Id).ToListAsync();
        //            var existing = await db.RolePermissions
        //                                   .Where(rp => rp.RoleId == role.Id)
        //                                   .Select(rp => rp.PermissionId)
        //                                   .ToListAsync();
        //            var toAdd = permIds.Except(existing)
        //                               .Select(pid => new RolePermission { RoleId = role.Id, PermissionId = pid });
        //            if (toAdd.Any())
        //            {
        //                db.RolePermissions.AddRange(toAdd);
        //                await db.SaveChangesAsync();
        //            }

        //            // Create admin user
        //            if (!await db.Users.AnyAsync(u => u.Email == m.AdminEmail))
        //            {
        //                var hasher = new PasswordHasher<ApplicationUser>();
        //                var admin = new ApplicationUser
        //                {
        //                    FirstName = "Admin",
        //                    LastName = "User",
        //                    MobileNumber = "N/A",
        //                    ImageUrl = "~/images/users/default.jpg",
        //                    GuarantorName = "N/A",
        //                    GuarantorAddress = "N/A",
        //                    GuarantorIDCARD = "N/A",
        //                    GuarantorPhoneNumber = "N/A",
        //                    UserName = m.AdminEmail,
        //                    NormalizedUserName = m.AdminEmail.ToUpperInvariant(),
        //                    Email = m.AdminEmail,
        //                    NormalizedEmail = m.AdminEmail.ToUpperInvariant(),
        //                    EmailConfirmed = true,
        //                    SecurityStamp = Guid.NewGuid().ToString("D")
        //                };
        //                admin.PasswordHash = hasher.HashPassword(admin, m.AdminPassword);

        //                db.Users.Add(admin);
        //                await db.SaveChangesAsync();

        //                db.UserRoles.Add(new IdentityUserRole<string>
        //                {
        //                    UserId = admin.Id,
        //                    RoleId = role.Id
        //                });
        //                await db.SaveChangesAsync();
        //            }
        //        }
        //    }
        //    catch
        //    {
        //        // Roll back if anything fails
        //        _master.Tenants.Remove(tenant);
        //        await _master.SaveChangesAsync();
        //        throw;
        //    }

        //    // STEP 3: Redirect to thank-you page
        //    return RedirectToAction("ThankYou", new
        //    {
        //        slug,
        //        email = m.AdminEmail,
        //        password = m.AdminPassword
        //    });
        //}

        // Thank-you page
        [HttpGet]
        public IActionResult ThankYou(string slug, string email, string password)
        {
            if (string.IsNullOrEmpty(slug))
                return RedirectToAction("Index");

            var vm = new RegistrationSuccessVM
            {
                StoreSlug = slug,
                LoginUrl = $"/{slug}/Identity/Account/Login",
                Email = email,
                Password = password
            };
            return View(vm);
        }



        /* ─────────── DETAILS ───────── */
        public async Task<IActionResult> Details(int id)
        {
            var t = await _master.Tenants.FindAsync(id);
            return t == null ? NotFound() : View(t);
        }

        /* ─────────── EDIT ──────────── */
        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var t = await _master.Tenants.FindAsync(id);
            return t == null ? NotFound() : View(t);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("Id,Slug,StoreName,AdminEmail")] Tenant m)
        {
            if (id != m.Id) return NotFound();
            if (!ModelState.IsValid) return View(m);

            try
            {
                _master.Update(m);
                await _master.SaveChangesAsync();
                TempData["ok"] = "Tenant updated.";
                return RedirectToAction(nameof(Index));
            }
            catch
            {
                ModelState.AddModelError("", "Error saving tenant.");
                return View(m);
            }
        }

        /* ─────────── DELETE ────────── */
        [HttpGet]
        public async Task<IActionResult> Delete(int id)
        {
            var t = await _master.Tenants.FindAsync(id);
            return t == null ? NotFound() : View(t);
        }


        [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var t = await _master.Tenants.FindAsync(id);
            if (t == null) return NotFound();

            /* 1) DROP tenant DB safely */
            try
            {
                var opts = new DbContextOptionsBuilder<ApplicationDbContext>()
                           .UseSqlServer(t.ConnectionString).Options;
                using var db = new ApplicationDbContext(opts);
                await db.Database.EnsureDeletedAsync();     // drops DB if exists
            }
            catch { /* swallow or log */ }

            /* 2) remove row from Master */
            _master.Tenants.Remove(t);
            await _master.SaveChangesAsync();

            TempData["ok"] = $"Tenant '{t.Slug}' deleted.";
            return RedirectToAction(nameof(List));
        }


    }

    /* ── DTO for Thank-You view ─────────────────────────────────────────── */
    public class RegistrationSuccessVM
    {
        public string StoreSlug { get; set; } = default!;
        public string LoginUrl { get; set; } = default!;
        public string Email { get; set; } = default!;
        public string Password { get; set; } = default!;
    }
}
