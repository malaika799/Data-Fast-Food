using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using POS.Data;
using POS.Models;
using POS.Services;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;

namespace POS.Services
{
    public class RolePermissionService : IRolePermissionService
    {
        private readonly ApplicationDbContext _context;
        private readonly RoleManager<IdentityRole> _roleManager;

        public RolePermissionService(ApplicationDbContext context, RoleManager<IdentityRole> roleManager)
        {
            _context = context;
            _roleManager = roleManager;
        }

        public async Task<List<Permission>> GetAllPermissionsAsync()
        {
            return await _context.Permissions.ToListAsync();
        }

        public async Task<List<int>> GetPermissionIdsForRoleAsync(string roleId)
        {
            return await _context.RolePermissions
                .Where(rp => rp.RoleId == roleId)
                .Select(rp => rp.PermissionId)
                .ToListAsync();
        }

        public async Task UpdateRolePermissionsAsync(string roleId, List<int> permissionIds)
        {
            // 1) Remove old RolePermissions in DB
            var oldRolePerms = _context.RolePermissions.Where(rp => rp.RoleId == roleId);
            _context.RolePermissions.RemoveRange(oldRolePerms);

            // 2) Insert new records
            var newRolePerms = permissionIds.Select(pid => new RolePermission
            {
                RoleId = roleId,
                PermissionId = pid
            });
            await _context.RolePermissions.AddRangeAsync(newRolePerms);
            await _context.SaveChangesAsync();

            // 3) Sync to Role Claims
            var role = await _roleManager.FindByIdAsync(roleId);
            if (role == null) return;

            // Remove old permission claims
            var existingClaims = await _roleManager.GetClaimsAsync(role);
            foreach (var c in existingClaims.Where(c => c.Type == "Permission"))
            {
                await _roleManager.RemoveClaimAsync(role, c);
            }

            // Add new permission claims
            var permissionNames = await _context.Permissions
                .Where(p => permissionIds.Contains(p.Id))
                .Select(p => p.Name)
                .ToListAsync();

            foreach (var permName in permissionNames)
            {
                await _roleManager.AddClaimAsync(role, new Claim("Permission", permName));
            }
        }
    }
}


