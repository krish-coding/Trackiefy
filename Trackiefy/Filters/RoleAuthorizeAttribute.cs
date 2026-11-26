using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Trackiefy.Helpers;

namespace Trackiefy.Filters
{
    /// <summary>
    /// Custom ASP.NET Core Authorization Filter enforcing both authentication
    /// (Cookie + Session) and role-based access control.
    ///
    /// Usage:
    ///   [RoleAuthorize("Admin")]
    ///   [RoleAuthorize("Employee")]
    ///   [RoleAuthorize("Admin", "Employee")]
    /// </summary>
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = false)]
    public class RoleAuthorizeAttribute : Attribute, IAuthorizationFilter
    {
        private readonly string[] _allowedRoles;

        public RoleAuthorizeAttribute(params string[] allowedRoles)
        {
            _allowedRoles = allowedRoles;
        }

        public void OnAuthorization(AuthorizationFilterContext context)
        {
            var httpContext = context.HttpContext;
            var session = httpContext.Session;

            // 1. Check Cookie authentication first, then synchronize Session if needed
            var user = httpContext.User;
            bool isCookieAuthenticated = user?.Identity?.IsAuthenticated ?? false;

            if (!isCookieAuthenticated && !SessionHelper.IsAuthenticated(session))
            {
                context.Result = new RedirectToActionResult("Login", "Account", new
                {
                    returnUrl = httpContext.Request.Path + httpContext.Request.QueryString
                });
                return;
            }

            // Determine role from Session first, falling back to Cookie ClaimTypes.Role
            string? role = SessionHelper.GetRoleName(session)
                           ?? user?.FindFirstValue(ClaimTypes.Role);

            // Restore essential Session keys from Cookie claims if session expired while cookie is valid
            if (!SessionHelper.IsAuthenticated(session) && isCookieAuthenticated && user != null)
            {
                if (int.TryParse(user.FindFirstValue(ClaimTypes.NameIdentifier), out int uid))
                {
                    session.SetInt32(SessionHelper.KeyUserId, uid);
                }
                if (!string.IsNullOrEmpty(user.Identity?.Name))
                {
                    session.SetString(SessionHelper.KeyUsername, user.Identity.Name);
                }
                var fullName = user.FindFirstValue("FullName");
                if (!string.IsNullOrEmpty(fullName))
                {
                    session.SetString(SessionHelper.KeyFullName, fullName);
                }
                if (!string.IsNullOrEmpty(role))
                {
                    session.SetString(SessionHelper.KeyRoleName, role);
                }
            }

            // 2. Enforce role membership when roles are specified
            if (_allowedRoles.Length > 0)
            {
                bool isAuthorized = !string.IsNullOrEmpty(role) &&
                    _allowedRoles.Any(r => string.Equals(r, role, StringComparison.OrdinalIgnoreCase));

                if (!isAuthorized)
                {
                    context.Result = new RedirectToActionResult("AccessDenied", "Account", null);
                }
            }
        }
    }
}
