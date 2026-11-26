namespace Trackiefy.Models.Domain
{
    /// <summary>
    /// Represents an organizational role (Admin or Employee).
    /// </summary>
    public class Role : BaseEntity
    {
        public string RoleName { get; set; } = string.Empty;

        public override string DisplayLabel => RoleName;
    }
}
