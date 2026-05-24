using Microsoft.AspNetCore.Identity;

namespace POS.Models
{
    public class RolePermission
    {
        public int Id { get; set; }

        // This will match IdentityRole.Id (string GUID typically)
        public string RoleId { get; set; }
        public IdentityRole Role { get; set; }

        public int PermissionId { get; set; }
        public Permission Permission { get; set; }
    }
}
