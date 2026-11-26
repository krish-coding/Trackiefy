using System.ComponentModel.DataAnnotations;

namespace Trackiefy.Models.Domain
{
    /// <summary>
    /// Represents a registered user (Admin or Employee) in the system.
    /// Demonstrates Data Annotations for model validation on the server side.
    /// </summary>
    public class User : BaseEntity
    {
        [Required(ErrorMessage = "Username is required.")]
        [StringLength(100, MinimumLength = 3, ErrorMessage = "Username must be 3–100 characters.")]
        public string Username { get; set; } = string.Empty;

        public string PasswordHash { get; set; } = string.Empty;

        [Required(ErrorMessage = "Full name is required.")]
        [StringLength(200, MinimumLength = 2, ErrorMessage = "Full name must be 2–200 characters.")]
        public string FullName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Email is required.")]
        [EmailAddress(ErrorMessage = "Invalid email format.")]
        public string Email { get; set; } = string.Empty;

        public int RoleId { get; set; }
        public string RoleName { get; set; } = string.Empty;

        public int? DepartmentId { get; set; }
        public string? DepartmentName { get; set; }

        public bool IsActive { get; set; } = true;

        public override string DisplayLabel => Username;

        /// <summary>Convenience property to check if this user is an Admin.</summary>
        public bool IsAdmin => string.Equals(RoleName, "Admin", StringComparison.OrdinalIgnoreCase);
    }
}
