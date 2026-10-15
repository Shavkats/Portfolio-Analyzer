using Microsoft.AspNetCore.Mvc;
using PortfolioApi.Services;
using PortfolioAnalyzer.Shared;

namespace PortfolioApi.Controllers;

[ApiController]
[Route("api/portfolio")]
public class PortfolioController : ControllerBase
{
    private readonly IPositionService _positionService;
    public PortfolioController(IPositionService positionService) => _positionService = positionService;

    [HttpGet("summary")]
    public async Task<ActionResult<PortfolioSummaryDto>> GetSummary()
        => Ok(await _positionService.GetPortfolioSummaryAsync());
}
