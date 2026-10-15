using Microsoft.AspNetCore.Mvc;
using PortfolioAnalyzer.Shared;
using PortfolioApi.Services;

namespace PortfolioApi.Controllers;

[ApiController]
[Route("api/analytics")]
public class AnalyticsController : ControllerBase
{
    private readonly IAnalyticsService _analyticsService;
    private readonly IRebalancingService _rebalancingService;

    public AnalyticsController(IAnalyticsService analyticsService, IRebalancingService rebalancingService)
    {
        _analyticsService = analyticsService;
        _rebalancingService = rebalancingService;
    }

    [HttpGet("performance")]
    public async Task<ActionResult<PerformanceMetricsDto>> GetPerformance([FromQuery] double riskFreeRate = 2.0)
        => Ok(await _analyticsService.GetPerformanceMetricsAsync(riskFreeRate));

    [HttpGet("correlation")]
    public async Task<ActionResult<CorrelationMatrixDto>> GetCorrelation()
        => Ok(await _analyticsService.GetCorrelationMatrixAsync());

    [HttpGet("sector-allocation")]
    public async Task<ActionResult<List<SectorAllocationDto>>> GetSectorAllocation()
        => Ok(await _analyticsService.GetSectorAllocationAsync());

    [HttpPost("rebalance")]
    public async Task<ActionResult<List<RebalanceSuggestionDto>>> GetRebalanceSuggestions(List<RebalanceTargetDto> targets)
    {
        var totalWeight = targets.Sum(t => t.TargetWeightPercent);

        // Allow a 0.5 percentage-point tolerance for rounding. 
        if (Math.Abs(totalWeight - 100.0) > 0.5)
        {
            return BadRequest(new { error = $"Target weights must sum to 100% (got {totalWeight:F1}%)." });
        }
        return Ok(await _rebalancingService.GetSuggestionsAsync(targets));
    }
}
