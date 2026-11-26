using System.ComponentModel.DataAnnotations;

namespace Trackiefy.Models.ViewModels
{
    /// <summary>
    /// ViewModel for the Admin "Create Asset" form.
    /// </summary>
    public class CreateAssetViewModel
    {
        [Required(ErrorMessage = "Asset tag is required.")]
        [RegularExpression(@"^[A-Z]{2,4}-[A-Z]{2,4}-\d{3}$",
            ErrorMessage = "Format: XX-YYY-000 (e.g. IT-LAP-001)")]
        [Display(Name = "Asset Tag")]
        public string AssetTag { get; set; } = string.Empty;

        [Required(ErrorMessage = "Asset name is required.")]
        [StringLength(200)]
        [Display(Name = "Asset Name")]
        public string AssetName { get; set; } = string.Empty;

        [StringLength(1000)]
        [Display(Name = "Description")]
        public string? Description { get; set; }

        [Required(ErrorMessage = "Category is required.")]
        [Display(Name = "Category")]
        public int CategoryId { get; set; }

        [Required(ErrorMessage = "Department is required.")]
        [Display(Name = "Department")]
        public int DepartmentId { get; set; }

        [Display(Name = "Condition")]
        public string Condition { get; set; } = "Good";

        [Range(0, 999999999.99)]
        [Display(Name = "Purchase Price")]
        public decimal? PurchasePrice { get; set; }

        [DataType(DataType.Date)]
        [Display(Name = "Purchase Date")]
        public DateTime? PurchaseDate { get; set; }

        // ── Dropdown data (populated by controller) ──
        public List<Domain.Category> Categories { get; set; } = new();
        public List<Domain.Department> Departments { get; set; } = new();
    }
}
