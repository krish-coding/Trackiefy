using System.Data;
using Trackiefy.Models.Domain;
using Trackiefy.Models.DTOs;

namespace Trackiefy.Interfaces
{
    /// <summary>
    /// Repository contract for asset CRUD and status queries.
    /// Mixes Connected Architecture (real-time single-asset lookups)
    /// with Disconnected Architecture (bulk inventory grids via DataSet/DataTable).
    /// </summary>
    public interface IAssetRepository
    {
        // ── Connected Architecture (SqlDataReader) ─────────────────

        /// <summary>Gets a single asset by primary key — real-time lookup.</summary>
        Asset? GetById(int assetId);

        /// <summary>Gets all assets the given employee is authorized to see.</summary>
        List<Asset> GetPermittedAssets(int userId);

        /// <summary>Creates a new asset. Returns the new AssetId.</summary>
        int Create(Asset asset);

        /// <summary>Updates an existing asset's details.</summary>
        void Update(Asset asset);

        /// <summary>Permanently deletes an asset and its logs/permissions.</summary>
        void Delete(int assetId);

        // ── Disconnected Architecture (DataSet / DataTable) ────────

        /// <summary>
        /// Returns ALL assets as a DataTable for the Admin inventory grid.
        /// Uses SqlDataAdapter → DataSet for offline filtering and sorting.
        /// </summary>
        DataTable GetAllAssetsDataTable();

        /// <summary>
        /// Returns the asset status breakdown as a list of DTOs.
        /// Used by the REST API endpoint.
        /// </summary>
        List<AssetStatusSummaryDto> GetStatusSummary();
    }
}
