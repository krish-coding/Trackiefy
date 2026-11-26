using System.Data;
using Microsoft.Data.SqlClient;
using Trackiefy.Helpers;
using Trackiefy.Interfaces;
using Trackiefy.Models.Domain;

namespace Trackiefy.Repositories
{
    /// <summary>
    /// ADO.NET implementation of ICategoryRepository.
    /// Uses Disconnected Architecture (SqlDataAdapter → DataTable) for GetAll,
    /// and Connected Architecture (SqlDataReader) for GetById.
    /// </summary>
    public class CategoryRepository : ICategoryRepository
    {
        private readonly DbConnectionHelper _db;

        public CategoryRepository(DbConnectionHelper db)
        {
            _db = db;
        }

        /// <inheritdoc />
        public List<Category> GetAll()
        {
            var categories = new List<Category>();

            using SqlConnection conn = _db.CreateConnection();
            using SqlCommand cmd = new(
                "SELECT CategoryId, CategoryName, Description FROM Categories ORDER BY CategoryName", conn);

            // Disconnected: load all categories into memory
            using SqlDataAdapter adapter = new(cmd);
            DataTable dt = new("Categories");
            adapter.Fill(dt);

            foreach (DataRow row in dt.Rows)
            {
                categories.Add(new Category
                {
                    Id = Convert.ToInt32(row["CategoryId"]),
                    CategoryName = row["CategoryName"].ToString()!,
                    Description = row["Description"] == DBNull.Value
                        ? null : row["Description"].ToString()
                });
            }

            return categories;
        }

        /// <inheritdoc />
        public Category? GetById(int categoryId)
        {
            using SqlConnection conn = _db.CreateConnection();
            using SqlCommand cmd = new(
                "SELECT CategoryId, CategoryName, Description FROM Categories WHERE CategoryId = @CategoryId", conn);

            cmd.Parameters.AddWithValue("@CategoryId", categoryId);

            conn.Open();
            using SqlDataReader reader = cmd.ExecuteReader();

            if (reader.Read())
            {
                return new Category
                {
                    Id = reader.GetInt32(reader.GetOrdinal("CategoryId")),
                    CategoryName = reader.GetString(reader.GetOrdinal("CategoryName")),
                    Description = reader.IsDBNull(reader.GetOrdinal("Description"))
                        ? null : reader.GetString(reader.GetOrdinal("Description"))
                };
            }

            return null;
        }
    }
}
