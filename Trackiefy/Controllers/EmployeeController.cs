using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Trackiefy.Exceptions;
using Trackiefy.Filters;
using Trackiefy.Helpers;
using Trackiefy.Interfaces;
using Trackiefy.Models.Domain;
using Trackiefy.Models.Enums;
using Trackiefy.Models.ViewModels;

namespace Trackiefy.Controllers
{
    /// <summary>
    /// Employee portal controller — displays ONLY assets explicitly authorized
    /// for the logged-in employee (via item-level or department-level permissions).
    /// Restricted items remain completely hidden.
    /// </summary>
    [RoleAuthorize("Employee", "Admin")]
    public class EmployeeController : Controller
    {
        private readonly IAssetRepository _assetRepo;
        private readonly IUserRepository _userRepo;
        private readonly ICheckoutRepository _checkoutRepo;
        private readonly IPermissionRepository _permRepo;

        public EmployeeController(
            IAssetRepository assetRepo,
            IUserRepository userRepo,
            ICheckoutRepository checkoutRepo,
            IPermissionRepository permRepo)
        {
            _assetRepo = assetRepo;
            _userRepo = userRepo;
            _checkoutRepo = checkoutRepo;
            _permRepo = permRepo;
        }

        private int CurrentUserId =>
            SessionHelper.GetUserId(HttpContext.Session)
            ?? int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        // ════════════════════════════════════════════════════════════
        //  RESTRICTED EMPLOYEE DASHBOARD
        // ════════════════════════════════════════════════════════════

        [HttpGet]
        public IActionResult Index()
        {
            int userId = CurrentUserId;
            var user = _userRepo.GetById(userId) ?? new User
            {
                Id = userId,
                Username = SessionHelper.GetUsername(HttpContext.Session) ?? string.Empty,
                FullName = SessionHelper.GetFullName(HttpContext.Session) ?? "Employee",
                DepartmentName = SessionHelper.GetDepartmentName(HttpContext.Session)
            };

            // Strictly filtered by SQL Server sp_GetPermittedAssets
            var permittedAssets = _assetRepo.GetPermittedAssets(userId);
            var myCheckouts = _checkoutRepo.GetHistory(userId: userId);

            var vm = new EmployeeDashboardViewModel
            {
                CurrentUser = user,
                PermittedAssets = permittedAssets,
                MyCheckouts = myCheckouts,
                TotalVisible = permittedAssets.Count,
                AvailableCount = permittedAssets.Count(a => a.Status == AssetStatus.Available),
                CheckedOutCount = myCheckouts.Count(c => c.Status == CheckoutStatus.CheckedOut)
            };

            return View(vm);
        }

        // ════════════════════════════════════════════════════════════
        //  ASSET DETAILS (Enforces UnauthorizedAssetAccessException)
        // ════════════════════════════════════════════════════════════

        [HttpGet]
        public IActionResult AssetDetails(int id)
        {
            int userId = CurrentUserId;

            try
            {
                var permittedAssets = _assetRepo.GetPermittedAssets(userId);
                var authorizedAsset = permittedAssets.FirstOrDefault(a => a.Id == id);

                if (authorizedAsset == null)
                {
                    throw new UnauthorizedAssetAccessException(userId, id);
                }

                ViewBag.CheckoutHistory = _checkoutRepo.GetHistory(assetId: id);
                return View(authorizedAsset);
            }
            catch (UnauthorizedAssetAccessException)
            {
                return RedirectToAction("AccessDenied", "Account");
            }
        }

        // ════════════════════════════════════════════════════════════
        //  CHECKOUT & RETURN (Uses IAllocatable & Custom Exceptions)
        // ════════════════════════════════════════════════════════════

        [HttpGet]
        public IActionResult Checkout(int id)
        {
            int userId = CurrentUserId;

            try
            {
                var asset = AuthorizeAndValidateForCheckout(userId, id);

                var vm = new CheckoutViewModel
                {
                    AssetId = asset.Id,
                    AssetTag = asset.AssetTag,
                    AssetName = asset.AssetName,
                    ExpectedReturnDate = DateTime.Today.AddDays(7)
                };
                return View(vm);
            }
            catch (UnauthorizedAssetAccessException)
            {
                return RedirectToAction("AccessDenied", "Account");
            }
            catch (AssetNotFoundException ex)
            {
                TempData["ErrorMessage"] = ex.Message;
                return RedirectToAction(nameof(Index));
            }
            catch (AssetAlreadyAllocatedException ex)
            {
                TempData["ErrorMessage"] = ex.Message;
                return RedirectToAction(nameof(Index));
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Checkout(CheckoutViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            int userId = CurrentUserId;

            try
            {
                var asset = AuthorizeAndValidateForCheckout(userId, model.AssetId);

                // Polymorphic IAllocatable.Allocate() check
                asset.Allocate(userId);

                _checkoutRepo.Checkout(model.AssetId, userId, model.ExpectedReturnDate, model.Notes);
                TempData["SuccessMessage"] = $"Asset '{asset.AssetTag}' checked out successfully.";
                return RedirectToAction(nameof(Index));
            }
            catch (UnauthorizedAssetAccessException)
            {
                return RedirectToAction("AccessDenied", "Account");
            }
            catch (AssetNotFoundException ex)
            {
                TempData["ErrorMessage"] = ex.Message;
                return RedirectToAction(nameof(Index));
            }
            catch (AssetAlreadyAllocatedException ex)
            {
                TempData["ErrorMessage"] = ex.Message;
                return RedirectToAction(nameof(Index));
            }
            catch (SqlException ex)
            {
                TempData["ErrorMessage"] = ex.Message;
                return View(model);
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult ReturnAsset(int checkoutId, string? notes)
        {
            int userId = CurrentUserId;

            try
            {
                var myActive = _checkoutRepo.GetHistory(userId: userId)
                    .FirstOrDefault(c => c.Id == checkoutId && c.Status == CheckoutStatus.CheckedOut);

                if (myActive == null)
                {
                    throw new InvalidCheckoutOperationException(
                        checkoutId,
                        "Active checkout record not found for your account.");
                }

                _checkoutRepo.Return(checkoutId, notes);
                TempData["SuccessMessage"] = $"Asset '{myActive.AssetTag}' returned successfully.";
            }
            catch (InvalidCheckoutOperationException ex)
            {
                TempData["ErrorMessage"] = ex.Message;
            }
            catch (SqlException ex)
            {
                TempData["ErrorMessage"] = ex.Message;
            }

            return RedirectToAction(nameof(Index));
        }

        // ════════════════════════════════════════════════════════════
        //  MANAGE ASSET (Requires Manage Permission Tier)
        // ════════════════════════════════════════════════════════════

        [HttpGet]
        public IActionResult ManageAsset(int id)
        {
            int userId = CurrentUserId;

            try
            {
                var permitted = _assetRepo.GetPermittedAssets(userId)
                    .FirstOrDefault(a => a.Id == id);

                if (permitted == null || permitted.PermissionLevel != PermissionLevel.Manage)
                {
                    throw new UnauthorizedAssetAccessException(
                        userId, id, "You do not have Manage permission for this asset.");
                }

                var fullAsset = _assetRepo.GetById(id) ?? throw new AssetNotFoundException(id);
                return View(fullAsset);
            }
            catch (UnauthorizedAssetAccessException)
            {
                return RedirectToAction("AccessDenied", "Account");
            }
            catch (AssetNotFoundException ex)
            {
                TempData["ErrorMessage"] = ex.Message;
                return RedirectToAction(nameof(Index));
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult ManageAsset(int id, AssetStatus status, AssetCondition condition, string? description)
        {
            int userId = CurrentUserId;

            try
            {
                var permitted = _assetRepo.GetPermittedAssets(userId)
                    .FirstOrDefault(a => a.Id == id);

                if (permitted == null || permitted.PermissionLevel != PermissionLevel.Manage)
                {
                    throw new UnauthorizedAssetAccessException(
                        userId, id, "You do not have Manage permission for this asset.");
                }

                var asset = _assetRepo.GetById(id) ?? throw new AssetNotFoundException(id);
                asset.Status = status;
                asset.Condition = condition;
                asset.Description = description?.Trim();

                _assetRepo.Update(asset);
                TempData["SuccessMessage"] = $"Asset '{asset.AssetTag}' updated.";
                return RedirectToAction(nameof(Index));
            }
            catch (UnauthorizedAssetAccessException)
            {
                return RedirectToAction("AccessDenied", "Account");
            }
            catch (AssetNotFoundException ex)
            {
                TempData["ErrorMessage"] = ex.Message;
                return RedirectToAction(nameof(Index));
            }
        }

        // ════════════════════════════════════════════════════════════
        //  PRIVATE HELPERS
        // ════════════════════════════════════════════════════════════

        private Asset AuthorizeAndValidateForCheckout(int userId, int assetId)
        {
            var asset = _assetRepo.GetById(assetId)
                ?? throw new AssetNotFoundException(assetId);

            var (assetPerms, deptPerms) = _permRepo.GetPermissionsForUser(userId);

            bool hasItemCheckout = assetPerms.Any(p =>
                p.AssetId == assetId &&
                (p.PermissionLevel == PermissionLevel.Checkout || p.PermissionLevel == PermissionLevel.Manage));

            bool hasDeptAccess = deptPerms.Any(d => d.DepartmentId == asset.DepartmentId);

            if (!hasItemCheckout && !hasDeptAccess)
            {
                throw new UnauthorizedAssetAccessException(
                    userId,
                    assetId,
                    $"You do not have checkout permission for asset '{asset.AssetTag}'.");
            }

            if (!asset.IsAvailableForCheckout)
            {
                throw new AssetAlreadyAllocatedException(asset.AssetTag, userId);
            }

            return asset;
        }
    }
}
