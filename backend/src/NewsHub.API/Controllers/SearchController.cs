namespace NewsHub.API.Controllers;

using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using NewsHub.API.Extensions;
using NewsHub.Application.Common.Interfaces;
using NewsHub.Application.Common.Models;
using NewsHub.Application.Features.Search.Queries.DiscoverEntities;

[ApiController]
[Route("api/v1/search")]
[AllowAnonymous]
public class SearchController(
    ISender mediator,
    ICorrelationIdProvider correlationIdProvider) : ControllerBase
{
    /// <summary>
    /// Gợi ý nhanh đa thực thể (Chuyên mục, Tác giả, Tòa soạn) cho thanh tìm kiếm nhanh.
    /// </summary>
    [HttpGet("discover")]
    [EnableRateLimiting(RateLimitingExtensions.PublicSearchPolicy)]
    public async Task<IActionResult> Discover(
        [FromQuery] string q,
        [FromQuery] int limit = 5,
        CancellationToken cancellationToken = default)
    {
        var correlationId = correlationIdProvider.GetCorrelationId();
        var result = await mediator.Send(new DiscoverEntitiesQuery(q, limit), cancellationToken);

        return Ok(ApiResponseFactory.Success(result, correlationId));
    }
}
