using System.Data;
using Microsoft.Data.SqlClient;
using Trackiefy.Helpers;
using Trackiefy.Interfaces;
using Trackiefy.Models.Domain;

namespace Trackiefy.Repositories
{
    /// <summary>
    /// ADO.NET implementation of IDepartmentRepository.
    /// Uses Disconnected Architecture (SqlDataAdapter → DataTable)
    /// for GetAll — departments are small reference data, ideal for
    /// loading entirely into memory and caching for dropdown population.
    /// </summary>
    public class DepartmentRepository : IDepartmentRepository
    {
        private readonly DbConnectionHelper _db;

        public DepartmentRepository(DbConnectionHelper db)
        {
            _db = db;
        }

        /// <inheritdoc />
        public List<Department> GetAll()
        {
            var departments = new List<Department>();

            // Disconnected Architecture: SqlDataAdapter fills a DataTable
            using SqlConnection conn = _db.CreateConnection();
            using SqlCommand cmd = new(
                "SELECT DepartmentId, DepartmentName, DepartmentCode, IsActive, CreatedAt " +
                "FROM Departments WHERE IsActive = 1 ORDER BY DepartmentName", conn);

            using SqlDataAdapter adapter = new(cmd);
            DataTable dt = new("Departments");
            adapter.Fill(dt);

            foreach (DataRow row in dt.Rows)
            {
                departments.Add(new Department
                {
                    Id = Convert.ToInt32(row["DepartmentId"]),
                    DepartmentName = row["DepartmentName"].ToString()!,
                    DepartmentCode = row["DepartmentCode"].ToString()!,
                    IsActive = Convert.ToBoolean(row["IsActive"]),
                    CreatedAt = Convert.ToDateTime(row["CreatedAt"])
                });
            }

            return departments;
        }

        /// <inheritdoc />
        public Department? GetById(int departmentId)
        {
            // Connected Architecture for single-row lookup
            using SqlConnection conn = _db.CreateConnection();
            using SqlCommand cmd = new(
                "SELECT DepartmentId, DepartmentName, DepartmentCode, IsActive, CreatedAt " +
                "FROM Departments WHERE DepartmentId = @DepartmentId", conn);

            cmd.Parameters.AddWithValue("@DepartmentId", departmentId);

            conn.Open();
            using SqlDataReader reader = cmd.ExecuteReader();

            if (reader.Read())
            {
                return new Department
                {
                    Id = reader.GetInt32(reader.GetOrdinal("DepartmentId")),
                    DepartmentName = reader.GetString(reader.GetOrdinal("DepartmentName")),
                    DepartmentCode = reader.GetString(reader.GetOrdinal("DepartmentCode")),
                    IsActive = reader.GetBoolean(reader.GetOrdinal("IsActive")),
                    CreatedAt = reader.GetDateTime(reader.GetOrdinal("CreatedAt"))
                };
            }

            return null;
        }
    }
}
