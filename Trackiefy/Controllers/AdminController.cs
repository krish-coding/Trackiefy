using System.Data;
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
    /// Admin portal controller — restricted exclusively to users with the Admin role.
    /// Manages assets, employees, granular permissions, and checkout audit logs.
    /// </summary>
    [RoleAuthorize("Admin")]
    public class AdminController : Controller
    {
        private readonly IAssetRepository _assetRepo;
        private readonly IUserRepository _userRepo;
        private readonly IPermissionRepository _permRepo;
        private readonly ICheckoutRepository _checkoutRepo;
        private readonly IDepartmentRepository _deptRepo;
        private readonly ICategoryRepository _catRepo;

        public AdminController(
            IAssetRepository assetRepo,
            IUserRepository userRepo,
            IPermissionRepository permRepo,
            ICheckoutRepository checkoutRepo,
            IDepartmentRepository deptRepo,
            ICategoryRepository catRepo)
        {
            _assetRepo = assetRepo;
            _userRepo = userRepo;
            _permRepo = permRepo;
            _checkoutRepo = checkoutRepo;
            _deptRepo = deptRepo;
            _catRepo = catRepo;
        }

        private int CurrentAdminId =>
            SessionHelper.GetUserId(HttpContext.Session)
            ?? int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        // ════════════════════════════════════════════════════════════
        //  DASHBOARD
        // ════════════════════════════════════════════════════════════

        [HttpGet]
        public IActionResult Index()
        {
            // Uses Disconnected Architecture DataTable for bulk stats
            DataTable allAssetsTable = _assetRepo.GetAllAssetsDataTable();
            var statusSummary = _assetRepo.GetStatusSummary();
            var employees = _userRepo.GetAllEmployees();
            var departments = _deptRepo.GetAll();
            var recentCheckouts = _checkoutRepo.GetHistory().Take(8).ToList();

            var recentAssets = new List<Asset>();
            foreach (DataRow row in allAssetsTable.AsEnumerable().Take(6))
            {
                recentAssets.Add(MapAssetFromDataRow(row));
            }

            var vm = new AdminDashboardViewModel
            {
                TotalAssets = allAssetsTable.AsEnumerable().Count(r => Convert.ToBoolean(r["IsActive"])),
                AvailableAssets = statusSummary.FirstOrDefault(s => s.Status == "Available")?.Count ?? 0,
                CheckedOutAssets = statusSummary.FirstOrDefault(s => s.Status == "CheckedOut")?.Count ?? 0,
                MaintenanceAssets = statusSummary.FirstOrDefault(s => s.Status == "Maintenance")?.Count ?? 0,
                RetiredAssets = statusSummary.FirstOrDefault(s => s.Status == "Retired")?.Count ?? 0,
                TotalEmployees = employees.Count,
                TotalDepartments = departments.Count,
                RecentCheckouts = recentCheckouts,
                RecentAssets = recentAssets
            };

            return View(vm);
        }

        // ════════════════════════════════════════════════════════════
        //  ASSETS MANAGEMENT (Disconnected Architecture Grid Filtering)
        // ════════════════════════════════════════════════════════════

        [HttpGet]
        public IActionResult Assets(string? search, string? status, int? departmentId)
        {
            // Disconnected Architecture: load entire DataTable and filter offline via DataView
            DataTable assetsTable = _assetRepo.GetAllAssetsDataTable();
            DataView view = assetsTable.DefaultView;

            var filters = new List<string>();
            if (!string.IsNullOrWhiteSpace(search))
            {
                string safeSearch = EscapeLikeValue(search.Trim());
                filters.Add($"(AssetTag LIKE '%{safeSearch}%' OR AssetName LIKE '%{safeSearch}%')");
            }
            if (!string.IsNullOrWhiteSpace(status))
            {
                string safeStatus = status.Trim().Replace("'", "''");
                filters.Add($"Status = '{safeStatus}'");
            }
            if (departmentId.HasValue)
            {
                filters.Add($"DepartmentId = {departmentId.Value}");
            }

            if (filters.Count > 0)
            {
                view.RowFilter = string.Join(" AND ", filters);
            }

            var filteredAssets = new List<Asset>();
            foreach (DataRowView drv in view)
            {
                filteredAssets.Add(MapAssetFromDataRow(drv.Row));
            }

            ViewBag.Departments = _deptRepo.GetAll();
            ViewBag.Search = search;
            ViewBag.Status = status;
            ViewBag.DepartmentId = departmentId;

            return View(filteredAssets);
        }

        /// <summary>
        /// Escapes a user-typed value for use inside a DataView.RowFilter LIKE clause.
        /// ' is doubled; [ ] * % are wrapped in brackets so they match literally
        /// instead of acting as wildcards or breaking the filter expression.
        /// </summary>
        private static string EscapeLikeValue(string value)
        {
            var sb = new System.Text.StringBuilder(value.Length);
            foreach (char ch in value)
            {
                switch (ch)
                {
                    case '\'': sb.Append("''"); break;
                    case '[':
                    case ']':
                    case '*':
                    case '%': sb.Append('[').Append(ch).Append(']'); break;
                    default: sb.Append(ch); break;
                }
            }
            return sb.ToString();
        }

        [HttpGet]
        public IActionResult CreateAsset()
        {
            var vm = new CreateAssetViewModel
            {
                Categories = _catRepo.GetAll(),
                Departments = _deptRepo.GetAll(),
                PurchaseDate = DateTime.Today
            };
            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult CreateAsset(CreateAssetViewModel model)
        {
            if (!ModelState.IsValid)
            {
                model.Categories = _catRepo.GetAll();
                model.Departments = _deptRepo.GetAll();
                return View(model);
            }

            var asset = new Asset
            {
                AssetTag = model.AssetTag.Trim().ToUpperInvariant(),
                AssetName = model.AssetName.Trim(),
                Description = model.Description?.Trim(),
                CategoryId = model.CategoryId,
                DepartmentId = model.DepartmentId,
                Condition = Enum.TryParse<AssetCondition>(model.Condition, out var cond)
                    ? cond : AssetCondition.Good,
                PurchasePrice = model.PurchasePrice,
                PurchaseDate = model.PurchaseDate
            };

            try
            {
                _assetRepo.Create(asset);
                TempData["SuccessMessage"] = $"Asset '{asset.AssetTag}' registered successfully.";
                return RedirectToAction(nameof(Assets));
            }
            catch (SqlException ex) when (ex.Number == 2627 || ex.Number == 2601)
            {
                ModelState.AddModelError(nameof(model.AssetTag), "An asset with this Asset Tag already exists.");
                model.Categories = _catRepo.GetAll();
                model.Departments = _deptRepo.GetAll();
                return View(model);
            }
        }

        [HttpGet]
        public IActionResult EditAsset(int id)
        {
            var asset = _assetRepo.GetById(id);
            if (asset == null)
            {
                TempData["ErrorMessage"] = $"Asset #{id} was not found.";
                return RedirectToAction(nameof(Assets));
            }

            ViewBag.Categories = _catRepo.GetAll();
            ViewBag.Departments = _deptRepo.GetAll();
            return View(asset);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult EditAsset(Asset model)
        {
            if (!ModelState.IsValid)
            {
                ViewBag.Categories = _catRepo.GetAll();
                ViewBag.Departments = _deptRepo.GetAll();
                return View(model);
            }

            var existing = _assetRepo.GetById(model.Id);
            if (existing == null)
            {
                throw new AssetNotFoundException(model.Id);
            }

            _assetRepo.Update(model);
            TempData["SuccessMessage"] = $"Asset '{model.AssetTag}' updated successfully.";
            return RedirectToAction(nameof(Assets));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult DeleteAsset(int id)
        {
            try
            {
                _assetRepo.Delete(id);
                TempData["SuccessMessage"] = "Asset deleted permanently.";
            }
            catch (SqlException ex)
            {
                TempData["ErrorMessage"] = ex.Message;
            }

            return RedirectToAction(nameof(Assets));
        }

        // ════════════════════════════════════════════════════════════
        //  EMPLOYEE ONBOARDING & MANAGEMENT
        // ════════════════════════════════════════════════════════════

        [HttpGet]
        public IActionResult Employees()
        {
            var employees = _userRepo.GetAllEmployees();
            return View(employees);
        }

        [HttpGet]
        public IActionResult CreateEmployee()
        {
            var vm = new CreateEmployeeViewModel
            {
                Departments = _deptRepo.GetAll()
            };
            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult CreateEmployee(CreateEmployeeViewModel model)
        {
            if (!ModelState.IsValid)
            {
                model.Departments = _deptRepo.GetAll();
                return View(model);
            }

            string passwordHash = PasswordHasher.ComputeHash(model.Password);

            try
            {
                _userRepo.CreateEmployee(
                    model.Username.Trim(),
                    passwordHash,
                    model.FullName.Trim(),
                    model.Email.Trim(),
                    model.DepartmentId);

                TempData["SuccessMessage"] = $"Employee '{model.FullName}' onboarded successfully.";
                return RedirectToAction(nameof(Employees));
            }
            catch (SqlException ex) when (ex.Number == 2627 || ex.Number == 2601)
            {
                ModelState.AddModelError(nameof(model.Username), "This username is already taken.");
                model.Departments = _deptRepo.GetAll();
                return View(model);
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult ToggleEmployeeStatus(int id, bool isActive)
        {
            _userRepo.SetActiveStatus(id, isActive);
            TempData["SuccessMessage"] = isActive
                ? "Employee account activated."
                : "Employee account deactivated.";
            return RedirectToAction(nameof(Employees));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult DeleteEmployee(int id)
        {
            try
            {
                _userRepo.DeleteEmployee(id);
                TempData["SuccessMessage"] = "Employee account deleted permanently.";
            }
            catch (SqlException ex)
            {
                TempData["ErrorMessage"] = ex.Message;
            }

            return RedirectToAction(nameof(Employees));
        }

        // ════════════════════════════════════════════════════════════
        //  GRANULAR & DEPARTMENT PERMISSIONS
        // ════════════════════════════════════════════════════════════

        [HttpGet]
        public IActionResult ManagePermissions(int id)
        {
            var employee = _userRepo.GetById(id);
            if (employee == null)
            {
                TempData["ErrorMessage"] = $"Employee #{id} not found.";
                return RedirectToAction(nameof(Employees));
            }

            var (assetPerms, deptPerms) = _permRepo.GetPermissionsForUser(id);
            var allAssetsTable = _assetRepo.GetAllAssetsDataTable();
            var allAssets = new List<Asset>();
            foreach (DataRow row in allAssetsTable.Rows)
            {
                if (Convert.ToBoolean(row["IsActive"]))
                {
                    allAssets.Add(MapAssetFromDataRow(row));
                }
            }

            var vm = new ManagePermissionsViewModel
            {
                Employee = employee,
                AssetPermissions = assetPerms,
                DepartmentPermissions = deptPerms,
                AllAssets = allAssets,
                AllDepartments = _deptRepo.GetAll()
            };

            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult GrantAssetPermission(int userId, int newAssetId, string newPermissionLevel)
        {
            _permRepo.GrantAssetPermission(userId, newAssetId, newPermissionLevel, CurrentAdminId);
            TempData["SuccessMessage"] = "Item-level permission granted.";
            return RedirectToAction(nameof(ManagePermissions), new { id = userId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult RevokeAssetPermission(int userId, int assetId)
        {
            _permRepo.RevokeAssetPermission(userId, assetId);
            TempData["SuccessMessage"] = "Item-level permission revoked.";
            return RedirectToAction(nameof(ManagePermissions), new { id = userId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult GrantDepartmentPermission(int userId, int newDepartmentId)
        {
            _permRepo.GrantDepartmentPermission(userId, newDepartmentId, CurrentAdminId);
            TempData["SuccessMessage"] = "Department-level permission granted.";
            return RedirectToAction(nameof(ManagePermissions), new { id = userId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult RevokeDepartmentPermission(int userId, int departmentId)
        {
            _permRepo.RevokeDepartmentPermission(userId, departmentId);
            TempData["SuccessMessage"] = "Department-level permission revoked.";
            return RedirectToAction(nameof(ManagePermissions), new { id = userId });
        }

        // ════════════════════════════════════════════════════════════
        //  CHECKOUT AUDIT LOGS
        // ════════════════════════════════════════════════════════════

        [HttpGet]
        public IActionResult CheckoutLogs(string? status)
        {
            // Disconnected Architecture: DataTable + DataView filtering
            DataTable historyTable = _checkoutRepo.GetHistoryDataTable();
            DataView view = historyTable.DefaultView;

            if (!string.IsNullOrWhiteSpace(status))
            {
                string safeStatus = status.Trim().Replace("'", "''");
                view.RowFilter = $"Status = '{safeStatus}'";
            }

            var logs = new List<CheckoutLog>();
            foreach (DataRowView drv in view)
            {
                DataRow r = drv.Row;
                logs.Add(new CheckoutLog
                {
                    Id = Convert.ToInt32(r["CheckoutId"]),
                    AssetId = Convert.ToInt32(r["AssetId"]),
                    AssetTag = r["AssetTag"].ToString()!,
                    AssetName = r["AssetName"].ToString()!,
                    UserId = Convert.ToInt32(r["UserId"]),
                    EmployeeName = r["EmployeeName"].ToString()!,
                    CheckoutDate = Convert.ToDateTime(r["CheckoutDate"]),
                    ExpectedReturnDate = r["ExpectedReturnDate"] == DBNull.Value
                        ? null : Convert.ToDateTime(r["ExpectedReturnDate"]),
                    ActualReturnDate = r["ActualReturnDate"] == DBNull.Value
                        ? null : Convert.ToDateTime(r["ActualReturnDate"]),
                    Status = Enum.Parse<CheckoutStatus>(r["Status"].ToString()!),
                    Notes = r["Notes"] == DBNull.Value ? null : r["Notes"].ToString()
                });
            }

            ViewBag.StatusFilter = status;
            return View(logs);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult ReturnAsset(int checkoutId, string? notes)
        {
            try
            {
                _checkoutRepo.Return(checkoutId, notes);
                TempData["SuccessMessage"] = $"Checkout #{checkoutId} marked as returned.";
            }
            catch (SqlException ex)
            {
                TempData["ErrorMessage"] = ex.Message;
            }

            return RedirectToAction(nameof(CheckoutLogs));
        }

        // ════════════════════════════════════════════════════════════
        //  PRIVATE HELPERS
        // ════════════════════════════════════════════════════════════

        private static Asset MapAssetFromDataRow(DataRow row)
        {
            return new Asset
            {
                Id = Convert.ToInt32(row["AssetId"]),
                AssetTag = row["AssetTag"].ToString()!,
                AssetName = row["AssetName"].ToString()!,
                Description = row["Description"] == DBNull.Value ? null : row["Description"].ToString(),
                CategoryName = row["CategoryName"].ToString()!,
                CategoryId = Convert.ToInt32(row["CategoryId"]),
                DepartmentName = row["DepartmentName"].ToString()!,
                DepartmentId = Convert.ToInt32(row["DepartmentId"]),
                Status = Enum.Parse<AssetStatus>(row["Status"].ToString()!),
                Condition = Enum.Parse<AssetCondition>(row["Condition"].ToString()!),
                PurchasePrice = row["PurchasePrice"] == DBNull.Value ? null : Convert.ToDecimal(row["PurchasePrice"]),
                PurchaseDate = row["PurchaseDate"] == DBNull.Value ? null : Convert.ToDateTime(row["PurchaseDate"]),
                IsActive = Convert.ToBoolean(row["IsActive"]),
                CreatedAt = Convert.ToDateTime(row["CreatedAt"])
            };
        }
    }
}
