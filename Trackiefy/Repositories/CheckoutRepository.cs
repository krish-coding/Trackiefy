using System.Data;
using Microsoft.Data.SqlClient;
using Trackiefy.Helpers;
using Trackiefy.Interfaces;
using Trackiefy.Models.Domain;
using Trackiefy.Models.Enums;

namespace Trackiefy.Repositories
{
    /// <summary>
    /// ADO.NET implementation of ICheckoutRepository.
    /// 
    /// Architecture demonstrated:
    ///   • Connected Architecture (SqlCommand + SqlDataReader) for Checkout,
    ///     Return, and GetHistory — real-time transactional operations.
    ///   • Disconnected Architecture (SqlDataAdapter → DataTable) for
    ///     GetHistoryDataTable — bulk history export for admin reporting.
    /// </summary>
    public class CheckoutRepository : ICheckoutRepository
    {
        private readonly DbConnectionHelper _db;

        public CheckoutRepository(DbConnectionHelper db)
        {
            _db = db;
        }

        // ════════════════════════════════════════════════════════════
        //  CONNECTED ARCHITECTURE — Transactional writes
        // ════════════════════════════════════════════════════════════

        /// <inheritdoc />
        public int Checkout(int assetId, int userId, DateTime expectedReturnDate, string? notes)
        {
            using SqlConnection conn = _db.CreateConnection();
            using SqlCommand cmd = new("sp_CheckoutAsset", conn)
            {
                CommandType = CommandType.StoredProcedure
            };

            cmd.Parameters.AddWithValue("@AssetId", assetId);
            cmd.Parameters.AddWithValue("@UserId", userId);
            cmd.Parameters.AddWithValue("@ExpectedReturnDate", expectedReturnDate);
            cmd.Parameters.AddWithValue("@Notes", (object?)notes ?? DBNull.Value);

            conn.Open();
            var result = cmd.ExecuteScalar();
            return Convert.ToInt32(result);
        }

        /// <inheritdoc />
        public void Return(int checkoutId, string? notes)
        {
            using SqlConnection conn = _db.CreateConnection();
            using SqlCommand cmd = new("sp_ReturnAsset", conn)
            {
                CommandType = CommandType.StoredProcedure
            };

            cmd.Parameters.AddWithValue("@CheckoutId", checkoutId);
            cmd.Parameters.AddWithValue("@Notes", (object?)notes ?? DBNull.Value);

            conn.Open();
            cmd.ExecuteNonQuery();
        }

        // ════════════════════════════════════════════════════════════
        //  CONNECTED ARCHITECTURE — SqlDataReader for history
        // ════════════════════════════════════════════════════════════

        /// <inheritdoc />
        public List<CheckoutLog> GetHistory(int? assetId = null, int? userId = null)
        {
            var logs = new List<CheckoutLog>();

            using SqlConnection conn = _db.CreateConnection();
            using SqlCommand cmd = new("sp_GetCheckoutHistory", conn)
            {
                CommandType = CommandType.StoredProcedure
            };

            // Optional filter parameters — pass DBNull.Value when null
            cmd.Parameters.AddWithValue("@AssetId", (object?)assetId ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@UserId", (object?)userId ?? DBNull.Value);

            conn.Open();
            using SqlDataReader reader = cmd.ExecuteReader();

            while (reader.Read())
            {
                logs.Add(MapCheckoutLogFromReader(reader));
            }

            return logs;
        }

        // ════════════════════════════════════════════════════════════
        //  DISCONNECTED ARCHITECTURE — SqlDataAdapter → DataTable
        // ════════════════════════════════════════════════════════════

        /// <inheritdoc />
        public DataTable GetHistoryDataTable(int? assetId = null, int? userId = null)
        {
            // Disconnected Architecture: load checkout history into an
            // in-memory DataTable for offline admin grid filtering/export.

            using SqlConnection conn = _db.CreateConnection();
            using SqlCommand cmd = new("sp_GetCheckoutHistory", conn)
            {
                CommandType = CommandType.StoredProcedure
            };

            cmd.Parameters.AddWithValue("@AssetId", (object?)assetId ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@UserId", (object?)userId ?? DBNull.Value);

            using SqlDataAdapter adapter = new(cmd);
            DataSet ds = new("CheckoutReport");
            adapter.Fill(ds, "History");

            return ds.Tables["History"]!;
        }

        // ════════════════════════════════════════════════════════════
        //  PRIVATE HELPERS
        // ════════════════════════════════════════════════════════════

        private static CheckoutLog MapCheckoutLogFromReader(SqlDataReader reader)
        {
            return new CheckoutLog
            {
                Id = reader.GetInt32(reader.GetOrdinal("CheckoutId")),
                AssetId = reader.GetInt32(reader.GetOrdinal("AssetId")),
                AssetTag = reader.GetString(reader.GetOrdinal("AssetTag")),
                AssetName = reader.GetString(reader.GetOrdinal("AssetName")),
                UserId = reader.GetInt32(reader.GetOrdinal("UserId")),
                EmployeeName = reader.GetString(reader.GetOrdinal("EmployeeName")),
                CheckoutDate = reader.GetDateTime(reader.GetOrdinal("CheckoutDate")),
                ExpectedReturnDate = reader.IsDBNull(reader.GetOrdinal("ExpectedReturnDate"))
                    ? null : reader.GetDateTime(reader.GetOrdinal("ExpectedReturnDate")),
                ActualReturnDate = reader.IsDBNull(reader.GetOrdinal("ActualReturnDate"))
                    ? null : reader.GetDateTime(reader.GetOrdinal("ActualReturnDate")),
                Status = Enum.Parse<CheckoutStatus>(reader.GetString(reader.GetOrdinal("Status"))),
                Notes = reader.IsDBNull(reader.GetOrdinal("Notes"))
                    ? null : reader.GetString(reader.GetOrdinal("Notes"))
            };
        }
    }
}
