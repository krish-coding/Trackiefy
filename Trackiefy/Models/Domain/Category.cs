namespace Trackiefy.Models.Domain
{
    /// <summary>
    /// Represents an asset classification (Laptop, Monitor, Vehicle, etc.).
    /// </summary>
    public class Category : BaseEntity
    {
        public string CategoryName { get; set; } = string.Empty;
        public string? Description { get; set; }

        public override string DisplayLabel => CategoryName;
    }
}
