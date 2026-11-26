using Trackiefy.Models.Domain;

namespace Trackiefy.Interfaces
{
    /// <summary>
    /// Repository contract for granting and revoking both
    /// item-level and department-level permissions.
    /// </summary>
    public interface IPermissionRepository
    {
        // ── Item-level (UserAssetPermissions) ──

        void GrantAssetPermission(int userId, int assetId, string permissionLevel, int grantedBy);
        void RevokeAssetPermission(int userId, int assetId);

        // ── Department-level (UserDepartmentPermissions) ──

        void GrantDepartmentPermission(int userId, int departmentId, int grantedBy);
        void RevokeDepartmentPermission(int userId, int departmentId);

        // ── Queries ──

        /// <summary>Gets all permissions (asset + department) for a specific user.</summary>
        (List<UserAssetPermission> AssetPerms, List<UserDepartmentPermission> DeptPerms)
            GetPermissionsForUser(int userId);
    }
}
