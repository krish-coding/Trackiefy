using Trackiefy.Interfaces;

namespace Trackiefy.Models.Domain
{
    /// <summary>
    /// Abstract base class for all persistent domain entities.
    /// Demonstrates OOP inheritance — every entity shares an Id and audit timestamp.
    /// Derived classes inherit these without duplication.
    /// </summary>
    public abstract class BaseEntity : IAuditable
    {
        public int Id { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.Now;

        /// <summary>
        /// Polymorphic display label — each entity overrides this
        /// to return its natural identifier (username, asset tag, etc.).
        /// </summary>
        public abstract string DisplayLabel { get; }

        public override string ToString() => $"{GetType().Name} [{DisplayLabel}]";
    }
}
