using POS.Models;

namespace POS.Services
{
    public interface IRolePermissionService
    {
        Task<List<Permission>> GetAllPermissionsAsync();
        Task<List<int>> GetPermissionIdsForRoleAsync(string roleId);
        Task UpdateRolePermissionsAsync(string roleId, List<int> permissionIds);
    }
}
