namespace Trackiefy.Exceptions
{
    /// <summary>
    /// Thrown when an operation references an asset that does not exist
    /// or has been soft-deleted (IsActive = false).
    /// </summary>
    public class AssetNotFoundException : Exception
    {
        public int AssetId { get; }

        public AssetNotFoundException(int assetId)
            : base($"Asset with ID {assetId} was not found or is inactive.")
        {
            AssetId = assetId;
        }

        public AssetNotFoundException(int assetId, string message)
            : base(message)
        {
            AssetId = assetId;
        }

        public AssetNotFoundException(int assetId, string message, Exception innerException)
            : base(message, innerException)
        {
            AssetId = assetId;
        }
    }
}
