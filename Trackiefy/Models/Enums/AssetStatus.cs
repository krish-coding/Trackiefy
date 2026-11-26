namespace Trackiefy.Models.Enums
{
    /// <summary>
    /// Represents the lifecycle status of a physical or logical asset.
    /// Maps to the CHECK constraint on Assets.Status in SQL Server.
    /// </summary>
    public enum AssetStatus
    {
        Available,
        CheckedOut,
        Maintenance,
        Retired
    }
}
