using BusinessLogicLayer.ServiceContracts;
using BusinessLogicLayer.Services;
using DataAccessLayer.Enums;
using Microsoft.AspNetCore.Mvc;

namespace IntelligentDoorManagementSystem.API.ApiControllers;

[ApiController]
[Route("api/[controller]")]
public class FeaturePricingController : ControllerBase
{
    private readonly IFeaturePricingService _featurePricingService;

    public FeaturePricingController(IFeaturePricingService featurePricingService)
    {
        _featurePricingService = featurePricingService;
    }

    [HttpGet]
    public async Task<IActionResult> GetAllFeaturePricingsAsync(
        int pageIndex = 1,
        int pageSize = 10,
        string searchTerm = "",
        FeatureType? featureType = null,
        CancellationToken cancellationToken = default)
    {
        var result = await _featurePricingService.GetAllAsync(
            pageIndex, pageSize, searchTerm, featureType, cancellationToken
        );

        if (result.Success)
        {
            return Ok(result);
        }

        return BadRequest(result);
    }

    [HttpPut("price/{id}")]
    public async Task<IActionResult> UpdatePriceAsync(
        Guid id,
        [FromBody] double price)
    {
        var result = await _featurePricingService.UpdatePriceAsync(id, price);

        if (result.Success)
        {
            return Ok(result);
        }

        return BadRequest(result);
    }
}