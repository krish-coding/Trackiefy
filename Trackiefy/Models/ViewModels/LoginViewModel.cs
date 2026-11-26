using System.ComponentModel.DataAnnotations;

namespace Trackiefy.Models.ViewModels
{
    /// <summary>
    /// ViewModel for the login page. Data Annotations drive both
    /// server-side validation and client-side jQuery Unobtrusive Validation.
    /// </summary>
    public class LoginViewModel
    {
        [Required(ErrorMessage = "Username is required.")]
        [Display(Name = "Username")]
        public string Username { get; set; } = string.Empty;

        [Required(ErrorMessage = "Password is required.")]
        [DataType(DataType.Password)]
        [Display(Name = "Password")]
        public string Password { get; set; } = string.Empty;

        public bool RememberMe { get; set; }

        /// <summary>Server-set error message shown after failed login.</summary>
        public string? ErrorMessage { get; set; }
    }
}
