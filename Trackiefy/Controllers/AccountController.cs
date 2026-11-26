using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Trackiefy.Helpers;
using Trackiefy.Interfaces;
using Trackiefy.Models.ViewModels;

namespace Trackiefy.Controllers
{
    /// <summary>
    /// Handles authentication (Login, Logout, AccessDenied) using
    /// Cookie Authentication + ASP.NET Core Session state.
    /// </summary>
    public class AccountController : Controller
    {
        private readonly IUserRepository _userRepo;

        public AccountController(IUserRepository userRepo)
        {
            _userRepo = userRepo;
        }

        [HttpGet]
        public IActionResult Login(string? returnUrl = null)
        {
            // Redirect already-authenticated users to their respective dashboard
            if (User.Identity?.IsAuthenticated == true || SessionHelper.IsAuthenticated(HttpContext.Session))
            {
                return RedirectToRoleDashboard();
            }

            ViewData["ReturnUrl"] = returnUrl;
            return View(new LoginViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel model, string? returnUrl = null)
        {
            ViewData["ReturnUrl"] = returnUrl;

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            string passwordHash = PasswordHasher.ComputeHash(model.Password);
            var user = _userRepo.Authenticate(model.Username.Trim(), passwordHash);

            if (user == null)
            {
                model.ErrorMessage = "Invalid username or password, or your account is inactive.";
                return View(model);
            }

            // 1. Populate ASP.NET Core Session
            SessionHelper.SetUserSession(HttpContext.Session, user);

            // 2. Issue secure Cookie Authentication principal
            var claims = new List<Claim>
            {
                new(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new(ClaimTypes.Name, user.Username),
                new(ClaimTypes.Role, user.RoleName),
                new("FullName", user.FullName)
            };

            if (user.DepartmentId.HasValue)
            {
                claims.Add(new Claim("DepartmentId", user.DepartmentId.Value.ToString()));
            }

            var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            var principal = new ClaimsPrincipal(identity);

            await HttpContext.SignInAsync(
                CookieAuthenticationDefaults.AuthenticationScheme,
                principal,
                new AuthenticationProperties
                {
                    IsPersistent = model.RememberMe,
                    ExpiresUtc = model.RememberMe
                        ? DateTimeOffset.UtcNow.AddDays(7)
                        : DateTimeOffset.UtcNow.AddMinutes(30)
                });

            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            {
                return Redirect(returnUrl);
            }

            return RedirectToRoleDashboard(user.RoleName);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            SessionHelper.ClearSession(HttpContext.Session);
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return RedirectToAction(nameof(Login));
        }

        [HttpGet]
        public IActionResult AccessDenied()
        {
            return View();
        }

        private IActionResult RedirectToRoleDashboard(string? roleName = null)
        {
            string? role = roleName
                ?? SessionHelper.GetRoleName(HttpContext.Session)
                ?? User.FindFirstValue(ClaimTypes.Role);

            if (string.Equals(role, "Admin", StringComparison.OrdinalIgnoreCase))
            {
                return RedirectToAction("Index", "Admin");
            }

            return RedirectToAction("Index", "Employee");
        }
    }
}
