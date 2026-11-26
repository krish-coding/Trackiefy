namespace Trackiefy.Models.Domain
{
    /// <summary>
    /// Represents an organizational department (IT, HR, Finance, etc.).
    /// Assets and users are grouped by department for access control.
    /// </summary>
    public class Department : BaseEntity
    {
        public string DepartmentName { get; set; } = string.Empty;
        public string DepartmentCode { get; set; } = string.Empty;
        public bool IsActive { get; set; } = true;

        public override string DisplayLabel => $"{DepartmentCode} - {DepartmentName}";
    }
}
