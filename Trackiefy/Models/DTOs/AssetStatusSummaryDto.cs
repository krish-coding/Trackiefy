namespace Trackiefy.Models.DTOs
{
    /// <summary>
    /// Data Transfer Object for the REST API endpoint (api/assets/status).
    /// Returns a lightweight JSON payload for real-time availability widgets.
    /// </summary>
    public class AssetStatusSummaryDto
    {
        public string Status { get; set; } = string.Empty;
        public int Count { get; set; }
    }

    /// <summary>
    /// Wrapper DTO for the full status API response.
    /// </summary>
    public class AssetStatusResponseDto
    {
        public int TotalAssets { get; set; }
        public List<AssetStatusSummaryDto> StatusBreakdown { get; set; } = new();
        public DateTime Timestamp { get; set; } = DateTime.UtcNow;
    }
}
