using System.ComponentModel.DataAnnotations;
using Trackiefy.Exceptions;
using Trackiefy.Interfaces;
using Trackiefy.Models.Enums;

namespace Trackiefy.Models.Domain
{
    /// <summary>
    /// Core domain entity representing a trackable, allocatable institutional asset.
    /// 
    /// OOP Concepts demonstrated:
    ///   • Inheritance  — extends BaseEntity (shared Id, CreatedAt, DisplayLabel).
    ///   • Interfaces   — implements ITrackable (status monitoring) and IAllocatable (checkout logic).
    ///   • Polymorphism — overrides DisplayLabel; GetStatusSummary provides runtime-varying output.
    ///   • Encapsulation — Allocate/Deallocate enforce business rules internally.
    /// </summary>
    public class Asset : BaseEntity, ITrackable, IAllocatable
    {
        // ── Core identity ──────────────────────────────────────────

        [Required(ErrorMessage = "Asset tag is required.")]
        [StringLength(50, ErrorMessage = "Asset tag must not exceed 50 characters.")]
        [RegularExpression(@"^[A-Z]{2,4}-[A-Z]{2,4}-\d{3}$",
            ErrorMessage = "Asset tag must follow the pattern XX-YYY-000 (e.g. IT-LAP-001).")]
        public string AssetTag { get; set; } = string.Empty;

        [Required(ErrorMessage = "Asset name is required.")]
        [StringLength(200, ErrorMessage = "Asset name must not exceed 200 characters.")]
        public string AssetName { get; set; } = string.Empty;

        [StringLength(1000)]
        public string? Description { get; set; }

        // ── Classification ─────────────────────────────────────────

        [Required(ErrorMessage = "Category is required.")]
        public int CategoryId { get; set; }
        public string CategoryName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Department is required.")]
        public int DepartmentId { get; set; }
        public string DepartmentName { get; set; } = string.Empty;

        // ── Status & Condition ─────────────────────────────────────

        public AssetStatus Status { get; set; } = AssetStatus.Available;
        public AssetCondition Condition { get; set; } = AssetCondition.Good;
        public bool IsActive { get; set; } = true;

        // ── Financial ──────────────────────────────────────────────

        [Range(0, 999999999.99, ErrorMessage = "Purchase price must be a positive value.")]
        public decimal? PurchasePrice { get; set; }

        [DataType(DataType.Date)]
        public DateTime? PurchaseDate { get; set; }

        // ── Permission context (populated by queries, not persisted) ──

        public PermissionLevel PermissionLevel { get; set; } = PermissionLevel.View;

        // ── ITrackable implementation ──────────────────────────────

        public string TrackingCode => AssetTag;

        public string GetStatusSummary()
        {
            return $"[{AssetTag}] {AssetName} — {Status} ({Condition})";
        }

        // ── IAllocatable implementation ────────────────────────────

        public bool IsAvailableForCheckout =>
            Status == AssetStatus.Available && IsActive;

        /// <summary>
        /// Marks this asset as checked out to the specified user.
        /// Throws <see cref="AssetAlreadyAllocatedException"/> if not available.
        /// </summary>
        public void Allocate(int userId)
        {
            if (!IsAvailableForCheckout)
            {
                throw new AssetAlreadyAllocatedException(AssetTag, userId);
            }
            Status = AssetStatus.CheckedOut;
        }

        /// <summary>
        /// Returns this asset to the available pool.
        /// </summary>
        public void Deallocate()
        {
            Status = AssetStatus.Available;
        }

        // ── BaseEntity override ────────────────────────────────────

        public override string DisplayLabel => $"{AssetTag} — {AssetName}";
    }
}
