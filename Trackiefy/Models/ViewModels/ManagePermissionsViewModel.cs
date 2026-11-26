using System.ComponentModel.DataAnnotations;
using Trackiefy.Models.Domain;

namespace Trackiefy.Models.ViewModels
{
    /// <summary>
    /// ViewModel for the Admin "Manage Permissions" page for a specific employee.
    /// </summary>
    public class ManagePermissionsViewModel
    {
        public User Employee { get; set; } = new();

        // Current permissions
        public List<UserAssetPermission> AssetPermissions { get; set; } = new();
        public List<UserDepartmentPermission> DepartmentPermissions { get; set; } = new();

        // Available items for granting new permissions
        public List<Asset> AllAssets { get; set; } = new();
        public List<Department> AllDepartments { get; set; } = new();

        // Form fields for adding a new permission
        [Display(Name = "Asset")]
        public int? NewAssetId { get; set; }

        [Display(Name = "Permission Level")]
        public string NewPermissionLevel { get; set; } = "View";

        [Display(Name = "Department")]
        public int? NewDepartmentId { get; set; }
    }
}
