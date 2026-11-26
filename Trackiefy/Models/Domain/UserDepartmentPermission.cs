namespace Trackiefy.Models.Domain
{
    /// <summary>
    /// Represents a department-level permission grant (User → all assets in a Department).
    /// </summary>
    public class UserDepartmentPermission : BaseEntity
    {
        public int UserId { get; set; }
        public int DepartmentId { get; set; }

        public string? DepartmentName { get; set; }

        public DateTime GrantedAt { get; set; } = DateTime.Now;
        public int GrantedBy { get; set; }

        public override string DisplayLabel => $"User {UserId} → Dept {DepartmentId}";
    }
}
