using System.Data;
using Microsoft.Data.SqlClient;
using Trackiefy.Helpers;
using Trackiefy.Interfaces;
using Trackiefy.Models.Domain;
using Trackiefy.Models.DTOs;
using Trackiefy.Models.Enums;

namespace Trackiefy.Repositories
{
    /// <summary>
    /// ADO.NET implementation of IAssetRepository.
    /// 
    /// Architecture demonstrated:
    ///   • Connected Architecture (SqlDataReader) for GetById, GetPermittedAssets —
    ///     real-time single/multi-row reads with forward-only cursor.
    ///   • Disconnected Architecture (SqlDataAdapter → DataSet/DataTable) for
    ///     GetAllAssetsDataTable — the entire inventory is loaded into an in-memory
    ///     DataTable that can be filtered, sorted, and bound to grids without
    ///     holding the database connection open.
    /// </summary>
    public class AssetRepository : IAssetRepository
    {
        private readonly DbConnectionHelper _db;

        public AssetRepository(DbConnectionHelper db)
        {
            _db = db;
        }

        // ════════════════════════════════════════════════════════════
        //  CONNECTED ARCHITECTURE — SqlDataReader
        // ════════════════════════════════════════════════════════════

        /// <inheritdoc />
        public Asset? GetById(int assetId)
        {
            using SqlConnection conn = _db.CreateConnection();
            using SqlCommand cmd = new("sp_GetAssetById", conn)
            {
                CommandType = CommandType.StoredProcedure
            };
            cmd.Parameters.AddWithValue("@AssetId", assetId);

            conn.Open();
            using SqlDataReader reader = cmd.ExecuteReader();

            if (reader.Read())
            {
                return MapAssetFromReader(reader);
            }

            return null;
        }

        /// <inheritdoc />
        public List<Asset> GetPermittedAssets(int userId)
        {
            var assets = new List<Asset>();

            using SqlConnection conn = _db.CreateConnection();
            using SqlCommand cmd = new("sp_GetPermittedAssets", conn)
            {
                CommandType = CommandType.StoredProcedure
            };
            cmd.Parameters.AddWithValue("@UserId", userId);

            conn.Open();
            // Connected: forward-only reader streams rows one-at-a-time
            using SqlDataReader reader = cmd.ExecuteReader();

            while (reader.Read())
            {
                assets.Add(new Asset
                {
                    Id = reader.GetInt32(reader.GetOrdinal("AssetId")),
                    AssetTag = reader.GetString(reader.GetOrdinal("AssetTag")),
                    AssetName = reader.GetString(reader.GetOrdinal("AssetName")),
                    Description = reader.IsDBNull(reader.GetOrdinal("Description"))
                        ? null : reader.GetString(reader.GetOrdinal("Description")),
                    CategoryName = reader.GetString(reader.GetOrdinal("CategoryName")),
                    DepartmentName = reader.GetString(reader.GetOrdinal("DepartmentName")),
                    Status = Enum.Parse<AssetStatus>(reader.GetString(reader.GetOrdinal("Status"))),
                    Condition = Enum.Parse<AssetCondition>(reader.GetString(reader.GetOrdinal("Condition"))),
                    PurchasePrice = reader.IsDBNull(reader.GetOrdinal("PurchasePrice"))
                        ? null : reader.GetDecimal(reader.GetOrdinal("PurchasePrice")),
                    PurchaseDate = reader.IsDBNull(reader.GetOrdinal("PurchaseDate"))
                        ? null : reader.GetDateTime(reader.GetOrdinal("PurchaseDate")),
                    PermissionLevel = Enum.Parse<PermissionLevel>(
                        reader.GetString(reader.GetOrdinal("PermissionLevel")))
                });
            }

            return assets;
        }

        // ════════════════════════════════════════════════════════════
        //  DISCONNECTED ARCHITECTURE — SqlDataAdapter → DataSet
        // ════════════════════════════════════════════════════════════

        /// <inheritdoc />
        public DataTable GetAllAssetsDataTable()
        {
            // Disconnected Architecture demonstration:
            //   1. SqlDataAdapter wraps the SqlCommand.
            //   2. DataSet is an in-memory database; DataTable is one "table" inside it.
            //   3. adapter.Fill() opens the connection, executes the query, fills the
            //      DataTable, and closes the connection — all automatically.
            //   4. The resulting DataTable can be filtered with DataView, sorted,
            //      and iterated without any live database connection.

            using SqlConnection conn = _db.CreateConnection();
            using SqlCommand cmd = new("sp_GetAllAssets", conn)
            {
                CommandType = CommandType.StoredProcedure
            };

            using SqlDataAdapter adapter = new(cmd);
            DataSet dataSet = new("InventoryReport");

            // Fill populates the DataSet with a table named "Assets"
            adapter.Fill(dataSet, "Assets");

            return dataSet.Tables["Assets"]!;
        }

        /// <inheritdoc />
        public List<AssetStatusSummaryDto> GetStatusSummary()
        {
            var summary = new List<AssetStatusSummaryDto>();

            using SqlConnection conn = _db.CreateConnection();
            using SqlCommand cmd = new("sp_GetAssetStatusSummary", conn)
            {
                CommandType = CommandType.StoredProcedure
            };

            conn.Open();
            using SqlDataReader reader = cmd.ExecuteReader();

            while (reader.Read())
            {
                summary.Add(new AssetStatusSummaryDto
                {
                    Status = reader.GetString(reader.GetOrdinal("Status")),
                    Count = reader.GetInt32(reader.GetOrdinal("Count"))
                });
            }

            return summary;
        }

        // ════════════════════════════════════════════════════════════
        //  WRITE OPERATIONS
        // ════════════════════════════════════════════════════════════

        /// <inheritdoc />
        public int Create(Asset asset)
        {
            using SqlConnection conn = _db.CreateConnection();
            using SqlCommand cmd = new("sp_CreateAsset", conn)
            {
                CommandType = CommandType.StoredProcedure
            };

            cmd.Parameters.AddWithValue("@AssetTag", asset.AssetTag);
            cmd.Parameters.AddWithValue("@AssetName", asset.AssetName);
            cmd.Parameters.AddWithValue("@Description", (object?)asset.Description ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@CategoryId", asset.CategoryId);
            cmd.Parameters.AddWithValue("@DepartmentId", asset.DepartmentId);
            cmd.Parameters.AddWithValue("@Condition", asset.Condition.ToString());
            cmd.Parameters.AddWithValue("@PurchasePrice", (object?)asset.PurchasePrice ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@PurchaseDate", (object?)asset.PurchaseDate ?? DBNull.Value);

            conn.Open();
            var result = cmd.ExecuteScalar();
            return Convert.ToInt32(result);
        }

        /// <inheritdoc />
        public void Update(Asset asset)
        {
            using SqlConnection conn = _db.CreateConnection();
            using SqlCommand cmd = new("sp_UpdateAsset", conn)
            {
                CommandType = CommandType.StoredProcedure
            };

            cmd.Parameters.AddWithValue("@AssetId", asset.Id);
            cmd.Parameters.AddWithValue("@AssetName", asset.AssetName);
            cmd.Parameters.AddWithValue("@Description", (object?)asset.Description ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@CategoryId", asset.CategoryId);
            cmd.Parameters.AddWithValue("@DepartmentId", asset.DepartmentId);
            cmd.Parameters.AddWithValue("@Status", asset.Status.ToString());
            cmd.Parameters.AddWithValue("@Condition", asset.Condition.ToString());
            cmd.Parameters.AddWithValue("@PurchasePrice", (object?)asset.PurchasePrice ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@PurchaseDate", (object?)asset.PurchaseDate ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@IsActive", asset.IsActive);

            conn.Open();
            cmd.ExecuteNonQuery();
        }

        /// <inheritdoc />
        public void Delete(int assetId)
        {
            using SqlConnection conn = _db.CreateConnection();
            using SqlCommand cmd = new("sp_DeleteAsset", conn)
            {
                CommandType = CommandType.StoredProcedure
            };

            cmd.Parameters.AddWithValue("@AssetId", assetId);

            conn.Open();
            cmd.ExecuteNonQuery();
        }

        // ════════════════════════════════════════════════════════════
        //  PRIVATE HELPERS
        // ════════════════════════════════════════════════════════════

        private static Asset MapAssetFromReader(SqlDataReader reader)
        {
            return new Asset
            {
                Id = reader.GetInt32(reader.GetOrdinal("AssetId")),
                AssetTag = reader.GetString(reader.GetOrdinal("AssetTag")),
                AssetName = reader.GetString(reader.GetOrdinal("AssetName")),
                Description = reader.IsDBNull(reader.GetOrdinal("Description"))
                    ? null : reader.GetString(reader.GetOrdinal("Description")),
                CategoryName = reader.GetString(reader.GetOrdinal("CategoryName")),
                CategoryId = reader.GetInt32(reader.GetOrdinal("CategoryId")),
                DepartmentName = reader.GetString(reader.GetOrdinal("DepartmentName")),
                DepartmentId = reader.GetInt32(reader.GetOrdinal("DepartmentId")),
                Status = Enum.Parse<AssetStatus>(reader.GetString(reader.GetOrdinal("Status"))),
                Condition = Enum.Parse<AssetCondition>(reader.GetString(reader.GetOrdinal("Condition"))),
                PurchasePrice = reader.IsDBNull(reader.GetOrdinal("PurchasePrice"))
                    ? null : reader.GetDecimal(reader.GetOrdinal("PurchasePrice")),
                PurchaseDate = reader.IsDBNull(reader.GetOrdinal("PurchaseDate"))
                    ? null : reader.GetDateTime(reader.GetOrdinal("PurchaseDate")),
                IsActive = reader.GetBoolean(reader.GetOrdinal("IsActive")),
                CreatedAt = reader.GetDateTime(reader.GetOrdinal("CreatedAt"))
            };
        }
    }
}
