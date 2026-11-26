using Trackiefy.Models.Domain;

namespace Trackiefy.Models.ViewModels
{
    /// <summary>
    /// ViewModel for the Employee dashboard — shows only permitted assets.
    /// </summary>
    public class EmployeeDashboardViewModel
    {
        public User CurrentUser { get; set; } = new();

        /// <summary>Assets the employee is authorized to see (via item or dept permissions).</summary>
        public List<Asset> PermittedAssets { get; set; } = new();

        /// <summary>Employee's own active checkouts.</summary>
        public List<CheckoutLog> MyCheckouts { get; set; } = new();

        // ── Quick stats ──
        public int TotalVisible { get; set; }
        public int AvailableCount { get; set; }
        public int CheckedOutCount { get; set; }
    }
}
