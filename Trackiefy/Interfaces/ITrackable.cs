using Trackiefy.Models.Enums;

namespace Trackiefy.Interfaces
{
    /// <summary>
    /// Contract for entities whose lifecycle status can be monitored.
    /// Demonstrates interface-based polymorphism — any domain object
    /// that is "trackable" (assets, shipments, work orders) implements this.
    /// </summary>
    public interface ITrackable
    {
        /// <summary>Unique business-facing identifier (e.g. asset tag).</summary>
        string TrackingCode { get; }

        /// <summary>Current lifecycle status.</summary>
        AssetStatus Status { get; set; }

        /// <summary>Physical or logical condition.</summary>
        AssetCondition Condition { get; set; }

        /// <summary>Whether the entity is still active in the system.</summary>
        bool IsActive { get; set; }

        /// <summary>Returns a human-readable status summary.</summary>
        string GetStatusSummary();
    }
}
