using System.Data;
using Trackiefy.Models.Domain;

namespace Trackiefy.Interfaces
{
    /// <summary>
    /// Repository contract for checkout/return operations and history queries.
    /// </summary>
    public interface ICheckoutRepository
    {
        /// <summary>
        /// Checks out an asset to a user. Returns the new CheckoutId.
        /// Connected Architecture: real-time transactional write.
        /// </summary>
        int Checkout(int assetId, int userId, DateTime expectedReturnDate, string? notes);

        /// <summary>Returns a checked-out asset.</summary>
        void Return(int checkoutId, string? notes);

        /// <summary>Gets checkout history filtered by asset and/or user. Connected Architecture.</summary>
        List<CheckoutLog> GetHistory(int? assetId = null, int? userId = null);

        /// <summary>
        /// Gets full checkout history as a DataTable for admin reporting.
        /// Disconnected Architecture: SqlDataAdapter → DataTable.
        /// </summary>
        DataTable GetHistoryDataTable(int? assetId = null, int? userId = null);
    }
}
