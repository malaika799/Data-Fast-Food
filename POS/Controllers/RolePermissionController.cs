using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using POS.Services;
using POS.ViewModels;
using System.Data;

namespace POS.Controllers
{
    [Authorize(Roles = "Admin")]
    public class RolePermissionController : Controller
    {
        private readonly RoleManager<IdentityRole> _roleManager;
        private readonly IRolePermissionService _service;

        public RolePermissionController(RoleManager<IdentityRole> roleManager,
                                        IRolePermissionService service)
        {
            _roleManager = roleManager;
            _service = service;
        }

        public IActionResult Index()
        {
            // Show the list of roles
            var roles = _roleManager.Roles.ToList();
            return View(roles);
        }

        public async Task<IActionResult> Manage(string roleId)
        {
            var role = await _roleManager.FindByIdAsync(roleId);
            if (role == null)
            {
                return NotFound();
            }

            var allPermissions = await _service.GetAllPermissionsAsync();
            var rolePermIds = await _service.GetPermissionIdsForRoleAsync(roleId);

            var vm = new ManageRolePermissionVM
            {
                RoleId = role.Id,
                RoleName = role.Name,
                PermissionCheckboxes = allPermissions.Select(p => new PermissionCheckboxItem
                {
                    PermissionId = p.Id,
                    Name = p.Name,
                    DisplayName = p.DisplayName,
                    IsAssigned = rolePermIds.Contains(p.Id)
                }).ToList()
            };

            return View(vm);
        }

        [HttpPost]
        public async Task<IActionResult> Manage(ManageRolePermissionVM vm)
        {
            // Gather the IDs of the checkboxes that are "IsAssigned = true"
            var selectedIds = vm.PermissionCheckboxes
                                .Where(x => x.IsAssigned)
                                .Select(x => x.PermissionId)
                                .ToList();

            await _service.UpdateRolePermissionsAsync(vm.RoleId, selectedIds);

            TempData["Success"] = "Permissions updated successfully!";
            return RedirectToAction(nameof(Index));
        }
    }
}
