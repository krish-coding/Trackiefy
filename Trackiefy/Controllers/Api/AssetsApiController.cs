using Microsoft.AspNetCore.Mvc;
using Trackiefy.Interfaces;
using Trackiefy.Models.DTOs;
using Trackiefy.Models.Enums;

namespace Trackiefy.Controllers.Api
{
    /// <summary>
    /// Lightweight RESTful API controller returning JSON for real-time
    /// availability widgets on the frontend.
    /// Endpoint: GET /api/assets/status
    /// </summary>
    [ApiController]
    [Route("api/assets")]
    public class AssetsApiController : ControllerBase
    {
        private readonly IAssetRepository _assetRepo;

        public AssetsApiController(IAssetRepository assetRepo)
        {
            _assetRepo = assetRepo;
        }

        /// <summary>
        /// Returns real-time asset status counts as JSON.
        /// Consumed by the live availability widget on Admin & Employee dashboards.
        /// </summary>
        [HttpGet("status")]
        public ActionResult<AssetStatusResponseDto> GetStatusSummary()
        {
            var breakdown = _assetRepo.GetStatusSummary();
            var response = new AssetStatusResponseDto
            {
                TotalAssets = breakdown.Sum(b => b.Count),
                StatusBreakdown = breakdown,
                Timestamp = DateTime.UtcNow
            };

            return Ok(response);
        }

        /// <summary>
        /// Returns real-time availability status for a single asset by ID.
        /// </summary>
        [HttpGet("status/{id:int}")]
        public ActionResult<AssetDto> GetAssetStatus(int id)
        {
            var asset = _assetRepo.GetById(id);
            if (asset == null || !asset.IsActive)
            {
                return NotFound(new { message = $"Asset #{id} not found." });
            }

            return Ok(new AssetDto
            {
                AssetId = asset.Id,
                AssetTag = asset.AssetTag,
                AssetName = asset.AssetName,
                Category = asset.CategoryName,
                Department = asset.DepartmentName,
                Status = asset.Status.ToString(),
                Condition = asset.Condition.ToString(),
                IsAvailable = asset.Status == AssetStatus.Available
            });
        }
    }
}
