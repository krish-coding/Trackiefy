using Trackiefy.Models.Domain;

namespace Trackiefy.Interfaces
{
    /// <summary>
    /// Repository contract for user authentication and CRUD operations.
    /// All implementations use ADO.NET Connected Architecture
    /// (SqlConnection → SqlCommand → SqlDataReader) for real-time, row-by-row reads.
    /// </summary>
    public interface IUserRepository
    {
        /// <summary>
        /// Authenticates a user by username and password hash.
        /// Returns null if credentials are invalid or the account is inactive.
        /// Connected Architecture: SqlDataReader for single-row real-time lookup.
        /// </summary>
        User? Authenticate(string username, string passwordHash);

        /// <summary>Gets a single user by their primary key.</summary>
        User? GetById(int userId);

        /// <summary>Gets all employees (role = Employee). Uses Disconnected Architecture.</summary>
        List<User> GetAllEmployees();

        /// <summary>Creates a new employee account. Returns the new UserId.</summary>
        int CreateEmployee(string username, string passwordHash, string fullName, string email, int departmentId);

        /// <summary>Toggles an employee's IsActive flag.</summary>
        void SetActiveStatus(int userId, bool isActive);

        /// <summary>Permanently deletes an employee and cleans up their permissions/logs.</summary>
        void DeleteEmployee(int userId);
    }
}
