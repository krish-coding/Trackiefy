using Trackiefy.Models.Domain;

namespace Trackiefy.Interfaces
{
    /// <summary>
    /// Repository contract for category lookups.
    /// Lightweight — primarily used to populate dropdowns.
    /// </summary>
    public interface ICategoryRepository
    {
        List<Category> GetAll();
        Category? GetById(int categoryId);
    }
}
