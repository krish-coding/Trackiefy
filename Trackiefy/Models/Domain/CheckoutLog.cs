using Trackiefy.Models.Enums;

namespace Trackiefy.Models.Domain
{
    /// <summary>
    /// Represents a checkout/return transaction for an asset.
    /// </summary>
    public class CheckoutLog : BaseEntity
    {
        public int AssetId { get; set; }
        public string AssetTag { get; set; } = string.Empty;
        public string AssetName { get; set; } = string.Empty;

        public int UserId { get; set; }
        public string EmployeeName { get; set; } = string.Empty;

        public DateTime CheckoutDate { get; set; }
        public DateTime? ExpectedReturnDate { get; set; }
        public DateTime? ActualReturnDate { get; set; }

        public CheckoutStatus Status { get; set; } = CheckoutStatus.CheckedOut;
        public string? Notes { get; set; }

        public override string DisplayLabel => $"Checkout #{Id}: {AssetTag} → {EmployeeName}";

        /// <summary>
        /// Whether this checkout is overdue based on the expected return date.
        /// </summary>
        public bool IsOverdue =>
            Status == CheckoutStatus.CheckedOut
            && ExpectedReturnDate.HasValue
            && DateTime.Now > ExpectedReturnDate.Value;
    }
}
