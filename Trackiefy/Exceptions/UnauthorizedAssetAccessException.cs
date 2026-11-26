namespace Trackiefy.Exceptions
{
    /// <summary>
    /// Thrown when a user attempts to access an asset they have no permission for.
    /// Demonstrates custom exception handling with meaningful business context.
    /// </summary>
    public class UnauthorizedAssetAccessException : Exception
    {
        public int UserId { get; }
        public int AssetId { get; }

        public UnauthorizedAssetAccessException(int userId, int assetId)
            : base($"User {userId} does not have permission to access asset {assetId}.")
        {
            UserId = userId;
            AssetId = assetId;
        }

        public UnauthorizedAssetAccessException(int userId, int assetId, string message)
            : base(message)
        {
            UserId = userId;
            AssetId = assetId;
        }

        public UnauthorizedAssetAccessException(int userId, int assetId, string message, Exception innerException)
            : base(message, innerException)
        {
            UserId = userId;
            AssetId = assetId;
        }
    }
}
