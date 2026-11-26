namespace Trackiefy.Interfaces
{
    /// <summary>
    /// Contract for entities that can be allocated (checked out) to a user.
    /// Demonstrates OOP interface segregation — not every trackable entity
    /// is allocatable (e.g. a software license may be tracked but not
    /// physically checked out the same way hardware is).
    /// </summary>
    public interface IAllocatable
    {
        /// <summary>Whether the entity is currently available for allocation.</summary>
        bool IsAvailableForCheckout { get; }

        /// <summary>
        /// Attempt to allocate this entity to the specified user.
        /// Throws AssetAlreadyAllocatedException if already checked out.
        /// </summary>
        void Allocate(int userId);

        /// <summary>
        /// Release the allocation, returning the entity to the available pool.
        /// </summary>
        void Deallocate();
    }
}
