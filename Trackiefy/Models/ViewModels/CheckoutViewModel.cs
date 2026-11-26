using System.ComponentModel.DataAnnotations;

namespace Trackiefy.Models.ViewModels
{
    /// <summary>
    /// ViewModel for the checkout form (Employee checks out an asset).
    /// </summary>
    public class CheckoutViewModel
    {
        [Required]
        public int AssetId { get; set; }

        public string AssetTag { get; set; } = string.Empty;
        public string AssetName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Expected return date is required.")]
        [DataType(DataType.Date)]
        [Display(Name = "Expected Return Date")]
        public DateTime ExpectedReturnDate { get; set; } = DateTime.Now.AddDays(7);

        [StringLength(500)]
        [Display(Name = "Notes")]
        public string? Notes { get; set; }
    }
}
