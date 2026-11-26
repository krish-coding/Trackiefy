using System.Data;
using Microsoft.Data.SqlClient;
using Trackiefy.Helpers;
using Trackiefy.Interfaces;
using Trackiefy.Models.Domain;
using Trackiefy.Models.Enums;

namespace Trackiefy.Repositories
{
    /// <summary>
    /// ADO.NET implementation of IPermissionRepository.
    /// Uses Connected Architecture for all operations — permission
    /// grants/revokes are real-time transactional writes, and the
    /// query uses SqlDataReader for forward-only reads.
    /// </summary>
    public class PermissionRepository : IPermissionRepository
    {
        private readonly DbConnectionHelper _db;

        public PermissionRepository(DbConnectionHelper db)
        {
            _db = db;
        }

        // ════════════════════════════════════════════════════════════
        //  GRANT / REVOKE — Connected Architecture writes
        // ════════════════════════════════════════════════════════════

        /// <inheritdoc />
        public void GrantAssetPermission(int userId, int assetId, string permissionLevel, int grantedBy)
        {
            using SqlConnection conn = _db.CreateConnection();
            using SqlCommand cmd = new("sp_GrantAssetPermission", conn)
            {
                CommandType = CommandType.StoredProcedure
            };

            cmd.Parameters.AddWithValue("@UserId", userId);
            cmd.Parameters.AddWithValue("@AssetId", assetId);
            cmd.Parameters.AddWithValue("@PermissionLevel", permissionLevel);
            cmd.Parameters.AddWithValue("@GrantedBy", grantedBy);

            conn.Open();
            cmd.ExecuteNonQuery();
        }

        /// <inheritdoc />
        public void RevokeAssetPermission(int userId, int assetId)
        {
            using SqlConnection conn = _db.CreateConnection();
            using SqlCommand cmd = new("sp_RevokeAssetPermission", conn)
            {
                CommandType = CommandType.StoredProcedure
            };

            cmd.Parameters.AddWithValue("@UserId", userId);
            cmd.Parameters.AddWithValue("@AssetId", assetId);

            conn.Open();
            cmd.ExecuteNonQuery();
        }

        /// <inheritdoc />
        public void GrantDepartmentPermission(int userId, int departmentId, int grantedBy)
        {
            using SqlConnection conn = _db.CreateConnection();
            using SqlCommand cmd = new("sp_GrantDepartmentPermission", conn)
            {
                CommandType = CommandType.StoredProcedure
            };

            cmd.Parameters.AddWithValue("@UserId", userId);
            cmd.Parameters.AddWithValue("@DepartmentId", departmentId);
            cmd.Parameters.AddWithValue("@GrantedBy", grantedBy);

            conn.Open();
            cmd.ExecuteNonQuery();
        }

        /// <inheritdoc />
        public void RevokeDepartmentPermission(int userId, int departmentId)
        {
            using SqlConnection conn = _db.CreateConnection();
            using SqlCommand cmd = new("sp_RevokeDepartmentPermission", conn)
            {
                CommandType = CommandType.StoredProcedure
            };

            cmd.Parameters.AddWithValue("@UserId", userId);
            cmd.Parameters.AddWithValue("@DepartmentId", departmentId);

            conn.Open();
            cmd.ExecuteNonQuery();
        }

        // ════════════════════════════════════════════════════════════
        //  QUERY — Connected Architecture reads (SqlDataReader)
        // ════════════════════════════════════════════════════════════

        /// <inheritdoc />
        public (List<UserAssetPermission> AssetPerms, List<UserDepartmentPermission> DeptPerms)
            GetPermissionsForUser(int userId)
        {
            var assetPerms = new List<UserAssetPermission>();
            var deptPerms = new List<UserDepartmentPermission>();

            using SqlConnection conn = _db.CreateConnection();
            using SqlCommand cmd = new("sp_GetPermissionsForUser", conn)
            {
                CommandType = CommandType.StoredProcedure
            };
            cmd.Parameters.AddWithValue("@UserId", userId);

            conn.Open();
            using SqlDataReader reader = cmd.ExecuteReader();

            // The stored procedure returns a UNION ALL result set with both
            // permission types distinguished by the PermissionType column.
            while (reader.Read())
            {
                string permType = reader.GetString(reader.GetOrdinal("PermissionType"));

                if (permType == "Asset")
                {
                    assetPerms.Add(new UserAssetPermission
                    {
                        Id = reader.GetInt32(reader.GetOrdinal("PermissionId")),
                        AssetId = reader.GetInt32(reader.GetOrdinal("AssetId")),
                        AssetTag = reader.IsDBNull(reader.GetOrdinal("AssetTag"))
                            ? null : reader.GetString(reader.GetOrdinal("AssetTag")),
                        AssetName = reader.IsDBNull(reader.GetOrdinal("AssetName"))
                            ? null : reader.GetString(reader.GetOrdinal("AssetName")),
                        PermissionLevel = Enum.Parse<PermissionLevel>(
                            reader.GetString(reader.GetOrdinal("PermissionLevel"))),
                        GrantedAt = reader.GetDateTime(reader.GetOrdinal("GrantedAt")),
                        UserId = userId
                    });
                }
                else // "Department"
                {
                    deptPerms.Add(new UserDepartmentPermission
                    {
                        Id = reader.GetInt32(reader.GetOrdinal("PermissionId")),
                        DepartmentId = reader.GetInt32(reader.GetOrdinal("DepartmentId")),
                        DepartmentName = reader.IsDBNull(reader.GetOrdinal("DepartmentName"))
                            ? null : reader.GetString(reader.GetOrdinal("DepartmentName")),
                        GrantedAt = reader.GetDateTime(reader.GetOrdinal("GrantedAt")),
                        UserId = userId
                    });
                }
            }

            return (assetPerms, deptPerms);
        }
    }
}
