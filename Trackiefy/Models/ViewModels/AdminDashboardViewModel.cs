using Trackiefy.Models.Domain;

namespace Trackiefy.Models.ViewModels
{
    /// <summary>
    /// ViewModel for the Admin dashboard — aggregated stats and recent activity.
    /// </summary>
    public class AdminDashboardViewModel
    {
        // ── Summary cards ──
        public int TotalAssets { get; set; }
        public int AvailableAssets { get; set; }
        public int CheckedOutAssets { get; set; }
        public int MaintenanceAssets { get; set; }
        public int RetiredAssets { get; set; }
        public int TotalEmployees { get; set; }
        public int TotalDepartments { get; set; }

        // ── Recent activity ──
        public List<CheckoutLog> RecentCheckouts { get; set; } = new();
        public List<Asset> RecentAssets { get; set; } = new();
    }
}
