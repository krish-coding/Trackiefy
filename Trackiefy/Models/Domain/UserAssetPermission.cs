using Trackiefy.Models.Enums;

namespace Trackiefy.Models.Domain
{
    /// <summary>
    /// Represents an item-level permission grant (User → specific Asset).
    /// </summary>
    public class UserAssetPermission : BaseEntity
    {
        public int UserId { get; set; }
        public int AssetId { get; set; }

        public string? AssetTag { get; set; }
        public string? AssetName { get; set; }

        public PermissionLevel PermissionLevel { get; set; } = PermissionLevel.View;

        public DateTime GrantedAt { get; set; } = DateTime.Now;
        public int GrantedBy { get; set; }

        public override string DisplayLabel => $"User {UserId} → Asset {AssetId} ({PermissionLevel})";
    }
}
