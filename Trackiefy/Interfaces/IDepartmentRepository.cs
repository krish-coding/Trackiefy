using Trackiefy.Models.Domain;

namespace Trackiefy.Interfaces
{
    /// <summary>
    /// Repository contract for department lookups.
    /// Lightweight — primarily used to populate dropdowns.
    /// </summary>
    public interface IDepartmentRepository
    {
        List<Department> GetAll();
        Department? GetById(int departmentId);
    }
}
