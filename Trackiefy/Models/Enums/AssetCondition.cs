namespace Trackiefy.Models.Enums
{
    /// <summary>
    /// Represents the physical condition of an asset.
    /// Maps to the CHECK constraint on Assets.Condition in SQL Server.
    /// </summary>
    public enum AssetCondition
    {
        New,
        Good,
        Fair,
        Poor,
        Damaged
    }
}
