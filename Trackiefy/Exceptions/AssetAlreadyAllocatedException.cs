namespace Trackiefy.Exceptions
{
    /// <summary>
    /// Thrown when a checkout is attempted on an asset that is already allocated.
    /// Encapsulates the asset tag and requesting user for diagnostics.
    /// </summary>
    public class AssetAlreadyAllocatedException : Exception
    {
        public string AssetTag { get; }
        public int RequestedByUserId { get; }

        public AssetAlreadyAllocatedException(string assetTag, int requestedByUserId)
            : base($"Asset '{assetTag}' is already allocated and cannot be checked out by user {requestedByUserId}.")
        {
            AssetTag = assetTag;
            RequestedByUserId = requestedByUserId;
        }

        public AssetAlreadyAllocatedException(string assetTag, int requestedByUserId, string message)
            : base(message)
        {
            AssetTag = assetTag;
            RequestedByUserId = requestedByUserId;
        }

        public AssetAlreadyAllocatedException(string assetTag, int requestedByUserId, string message, Exception innerException)
            : base(message, innerException)
        {
            AssetTag = assetTag;
            RequestedByUserId = requestedByUserId;
        }
    }
}
