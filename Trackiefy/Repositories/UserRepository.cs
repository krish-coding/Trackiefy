using Microsoft.Data.SqlClient;
using Trackiefy.Helpers;
using Trackiefy.Interfaces;
using Trackiefy.Models.Domain;

namespace Trackiefy.Repositories
{
    /// <summary>
    /// ADO.NET implementation of IUserRepository.
    /// 
    /// Architecture demonstrated:
    ///   • Connected Architecture (SqlConnection → SqlCommand → SqlDataReader)
    ///     for Authenticate and GetById — real-time, single-row lookups where
    ///     we read forward-only and close immediately.
    ///   • Disconnected Architecture (SqlDataAdapter → DataTable)
    ///     for GetAllEmployees — bulk data loaded into memory for grid display.
    ///   • Strictly parameterized queries (@param) to prevent SQL injection.
    ///   • Stored procedures for all database operations.
    /// </summary>
    public class UserRepository : IUserRepository
    {
        private readonly DbConnectionHelper _db;

        public UserRepository(DbConnectionHelper db)
        {
            _db = db;
        }

        // ════════════════════════════════════════════════════════════
        //  CONNECTED ARCHITECTURE — SqlDataReader (forward-only, real-time)
        // ════════════════════════════════════════════════════════════

        /// <inheritdoc />
        public User? Authenticate(string username, string passwordHash)
        {
            // Connected Architecture: open connection → execute reader → read row → close
            using SqlConnection conn = _db.CreateConnection();
            using SqlCommand cmd = new("sp_AuthenticateUser", conn)
            {
                CommandType = System.Data.CommandType.StoredProcedure
            };

            // Parameterized inputs — prevents SQL injection
            cmd.Parameters.AddWithValue("@Username", username);
            cmd.Parameters.AddWithValue("@PasswordHash", passwordHash);

            conn.Open();
            using SqlDataReader reader = cmd.ExecuteReader();

            if (reader.Read())
            {
                return MapUserFromReader(reader);
            }

            return null; // Invalid credentials or inactive account
        }

        /// <inheritdoc />
        public User? GetById(int userId)
        {
            using SqlConnection conn = _db.CreateConnection();
            using SqlCommand cmd = new("sp_GetUserById", conn)
            {
                CommandType = System.Data.CommandType.StoredProcedure
            };
            cmd.Parameters.AddWithValue("@UserId", userId);

            conn.Open();
            using SqlDataReader reader = cmd.ExecuteReader();

            if (reader.Read())
            {
                return new User
                {
                    Id = reader.GetInt32(reader.GetOrdinal("UserId")),
                    Username = reader.GetString(reader.GetOrdinal("Username")),
                    FullName = reader.GetString(reader.GetOrdinal("FullName")),
                    Email = reader.GetString(reader.GetOrdinal("Email")),
                    RoleName = reader.GetString(reader.GetOrdinal("RoleName")),
                    RoleId = reader.GetInt32(reader.GetOrdinal("RoleId")),
                    DepartmentName = reader.IsDBNull(reader.GetOrdinal("DepartmentName"))
                        ? null : reader.GetString(reader.GetOrdinal("DepartmentName")),
                    DepartmentId = reader.IsDBNull(reader.GetOrdinal("DepartmentId"))
                        ? null : reader.GetInt32(reader.GetOrdinal("DepartmentId")),
                    IsActive = reader.GetBoolean(reader.GetOrdinal("IsActive")),
                    CreatedAt = reader.GetDateTime(reader.GetOrdinal("CreatedAt"))
                };
            }

            return null;
        }

        // ════════════════════════════════════════════════════════════
        //  DISCONNECTED ARCHITECTURE — SqlDataAdapter → DataTable
        // ════════════════════════════════════════════════════════════

        /// <inheritdoc />
        public List<User> GetAllEmployees()
        {
            // Disconnected Architecture: SqlDataAdapter fills a DataTable in memory.
            // The connection is opened and closed automatically by the adapter.
            // Data can be filtered/sorted in memory without holding the connection open.
            var employees = new List<User>();

            using SqlConnection conn = _db.CreateConnection();
            using SqlCommand cmd = new("sp_GetAllEmployees", conn)
            {
                CommandType = System.Data.CommandType.StoredProcedure
            };

            // SqlDataAdapter + DataTable = Disconnected Architecture
            using var adapter = new SqlDataAdapter(cmd);
            var dataTable = new System.Data.DataTable("Employees");
            adapter.Fill(dataTable); // Connection opens, fills, closes automatically

            // Iterate over the in-memory DataTable rows
            foreach (System.Data.DataRow row in dataTable.Rows)
            {
                employees.Add(new User
                {
                    Id = Convert.ToInt32(row["UserId"]),
                    Username = row["Username"].ToString()!,
                    FullName = row["FullName"].ToString()!,
                    Email = row["Email"].ToString()!,
                    DepartmentName = row["DepartmentName"] == DBNull.Value
                        ? null : row["DepartmentName"].ToString(),
                    DepartmentId = row["DepartmentId"] == DBNull.Value
                        ? null : Convert.ToInt32(row["DepartmentId"]),
                    IsActive = Convert.ToBoolean(row["IsActive"]),
                    CreatedAt = Convert.ToDateTime(row["CreatedAt"])
                });
            }

            return employees;
        }

        // ════════════════════════════════════════════════════════════
        //  WRITE OPERATIONS — SqlCommand.ExecuteScalar / ExecuteNonQuery
        // ════════════════════════════════════════════════════════════

        /// <inheritdoc />
        public int CreateEmployee(string username, string passwordHash, string fullName, string email, int departmentId)
        {
            using SqlConnection conn = _db.CreateConnection();
            using SqlCommand cmd = new("sp_CreateEmployee", conn)
            {
                CommandType = System.Data.CommandType.StoredProcedure
            };

            cmd.Parameters.AddWithValue("@Username", username);
            cmd.Parameters.AddWithValue("@PasswordHash", passwordHash);
            cmd.Parameters.AddWithValue("@FullName", fullName);
            cmd.Parameters.AddWithValue("@Email", email);
            cmd.Parameters.AddWithValue("@DepartmentId", departmentId);

            conn.Open();
            // ExecuteScalar returns the first column of the first row (NewUserId)
            var result = cmd.ExecuteScalar();
            return Convert.ToInt32(result);
        }

        /// <inheritdoc />
        public void SetActiveStatus(int userId, bool isActive)
        {
            using SqlConnection conn = _db.CreateConnection();
            using SqlCommand cmd = new(
                "UPDATE Users SET IsActive = @IsActive WHERE UserId = @UserId", conn);

            cmd.Parameters.AddWithValue("@UserId", userId);
            cmd.Parameters.AddWithValue("@IsActive", isActive);

            conn.Open();
            cmd.ExecuteNonQuery();
        }

        /// <inheritdoc />
        public void DeleteEmployee(int userId)
        {
            using SqlConnection conn = _db.CreateConnection();
            using SqlCommand cmd = new("sp_DeleteEmployee", conn)
            {
                CommandType = System.Data.CommandType.StoredProcedure
            };

            cmd.Parameters.AddWithValue("@UserId", userId);

            conn.Open();
            cmd.ExecuteNonQuery();
        }

        // ════════════════════════════════════════════════════════════
        //  PRIVATE HELPERS
        // ════════════════════════════════════════════════════════════

        /// <summary>Maps a SqlDataReader row to a User domain object.</summary>
        private static User MapUserFromReader(SqlDataReader reader)
        {
            return new User
            {
                Id = reader.GetInt32(reader.GetOrdinal("UserId")),
                Username = reader.GetString(reader.GetOrdinal("Username")),
                FullName = reader.GetString(reader.GetOrdinal("FullName")),
                Email = reader.GetString(reader.GetOrdinal("Email")),
                RoleName = reader.GetString(reader.GetOrdinal("RoleName")),
                DepartmentName = reader.IsDBNull(reader.GetOrdinal("DepartmentName"))
                    ? null : reader.GetString(reader.GetOrdinal("DepartmentName")),
                DepartmentId = reader.IsDBNull(reader.GetOrdinal("DepartmentId"))
                    ? null : reader.GetInt32(reader.GetOrdinal("DepartmentId")),
                IsActive = reader.GetBoolean(reader.GetOrdinal("IsActive"))
            };
        }
    }
}
