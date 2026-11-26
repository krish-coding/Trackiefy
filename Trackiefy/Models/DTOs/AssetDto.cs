namespace Trackiefy.Models.DTOs
{
    /// <summary>
    /// Lightweight DTO for a single asset returned from the REST API.
    /// </summary>
    public class AssetDto
    {
        public int AssetId { get; set; }
        public string AssetTag { get; set; } = string.Empty;
        public string AssetName { get; set; } = string.Empty;
        public string Category { get; set; } = string.Empty;
        public string Department { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public string Condition { get; set; } = string.Empty;
        public bool IsAvailable { get; set; }
    }
}
