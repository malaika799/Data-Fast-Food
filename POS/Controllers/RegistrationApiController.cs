using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using POS.Data;
using POS.Models;

namespace POS.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [AllowAnonymous]
    public class RegistrationApiController : ControllerBase
    {
        private readonly MasterDbContext _master;
        private readonly IConfiguration _cfg;
        private readonly IPasswordHasher<ApplicationUser> _passwordHasher;

        public RegistrationApiController(
            MasterDbContext master,
            IConfiguration cfg,
            IPasswordHasher<ApplicationUser> passwordHasher)
        {
            _master = master;
            _cfg = cfg;
            _passwordHasher = passwordHasher;
        }

        /* ──────────────────────────────
         *   POST  /api/RegistrationApi
         * ────────────────────────────── */
        [HttpPost]
        public async Task<IActionResult> Post([FromBody] TenantRegistrationModel m)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            /* 0)  Duplicate‑slug guard
             * ─────────────────────── */
            var slug = m.Slug.Trim().ToLowerInvariant();
            if (await _master.Tenants.AnyAsync(t => t.Slug == slug))
                return Conflict(new { message = "Slug already taken." });

            /* 1)  Create master record
             * ─────────────────────── */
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
                /* 2)  Migrate & seed tenant DB
                 * ─────────────────────────── */
                var opts = new DbContextOptionsBuilder<ApplicationDbContext>()
                              .UseSqlServer(conn)
                              .Options;

                /* 2a) Run EF migrations */
                using (var db = new ApplicationDbContext(opts))
                    await db.Database.MigrateAsync();

                /* 2b) Seed roles + permissions + admin user */
                using (var db = new ApplicationDbContext(opts))
                {
                    /* ── Ensure “Admin” role ─────────────── */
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

                    /* ── Grant ALL permissions to Admin ──── */
                    var allPerms = await db.Permissions.ToListAsync();
                    var oldRPs = db.RolePermissions
                                       .Where(rp => rp.RoleId == adminRole.Id);

                    db.RolePermissions.RemoveRange(oldRPs);

                    var newRPs = allPerms.Select(p => new RolePermission
                    {
                        RoleId = adminRole.Id,
                        PermissionId = p.Id
                    });
                    db.RolePermissions.AddRange(newRPs);

                    /* ── Refresh Permission role‑claims ─── */
                    var oldClaims = db.Set<IdentityRoleClaim<string>>()
                                      .Where(c => c.RoleId == adminRole.Id);
                    db.Set<IdentityRoleClaim<string>>().RemoveRange(oldClaims);

                    var newClaims = allPerms.Select(p => new IdentityRoleClaim<string>
                    {
                        RoleId = adminRole.Id,
                        ClaimType = "Permission",
                        ClaimValue = p.Name
                    });
                    db.Set<IdentityRoleClaim<string>>().AddRange(newClaims);

                    /* ── Create Admin user if missing ───── */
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
            }
            catch
            {
                /* Roll back master record on ANY failure */
                _master.Tenants.Remove(tenant);
                await _master.SaveChangesAsync();
                return StatusCode(500, new { message = "Registration failed." });
            }

            /* 3)  Success JSON payload
             * ─────────────────────── */
            return Ok(new
            {
                slug,
                loginUrl = $"/{slug}/Identity/Account/Login",
                email = m.AdminEmail,
                password = m.AdminPassword
            });
        }
    }
}
