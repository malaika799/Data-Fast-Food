using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using POS.ViewModels; // For RoleCreateViewModel
using System.Linq;
using System.Threading.Tasks;

namespace POS.Controllers
{
    [Authorize(Roles = "Admin")]
    public class RoleController : Controller
    {
        private readonly RoleManager<IdentityRole> _roleManager;

        public RoleController(RoleManager<IdentityRole> roleManager)
        {
            _roleManager = roleManager;
        }

        // GET: /Role/Index
        public IActionResult Index()
        {
            var roles = _roleManager.Roles.ToList();
            return View(roles);
        }

        // POST: /Role/Create (AJAX)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(RoleCreateViewModel model)
        {
            if (!ModelState.IsValid)
                return Json(new { success = false, message = "Invalid form data." });

            // Check if role name already exists
            if (await _roleManager.RoleExistsAsync(model.Name))
            {
                return Json(new { success = false, message = $"Role '{model.Name}' already exists." });
            }

            // Create the new role
            var identityRole = new IdentityRole(model.Name);
            var result = await _roleManager.CreateAsync(identityRole);
            if (!result.Succeeded)
            {
                var errors = string.Join("; ", result.Errors.Select(e => e.Description));
                return Json(new { success = false, message = errors });
            }

            TempData["success"] = "New Role Added Successfully!";
            return Json(new
            {
                success = true,
                message = $"Role '{model.Name}' created successfully.",
                newRole = new
                {
                    id = identityRole.Id,
                    name = identityRole.Name
                }
            });
        }

        // POST: /Role/Delete (AJAX) - using roleName
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(string roleName)
        {
            // 1) Find role by name
            var role = await _roleManager.FindByNameAsync(roleName);
            if (role == null)
            {
                return Json(new { success = false, message = "Role not found." });
            }

            // 2) Delete role
            var result = await _roleManager.DeleteAsync(role);
            if (!result.Succeeded)
            {
                return Json(new { success = false, message = "Error deleting role." });
            }

            // 3) Return success
            return Json(new { success = true });
        }
    }
}
