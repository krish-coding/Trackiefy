namespace Trackiefy.Interfaces
{
    /// <summary>
    /// Contract for entities that carry creation/modification audit timestamps.
    /// Applied to all persistent domain objects via the BaseEntity base class.
    /// </summary>
    public interface IAuditable
    {
        DateTime CreatedAt { get; set; }
    }
}
