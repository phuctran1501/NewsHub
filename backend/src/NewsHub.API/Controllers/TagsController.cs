namespace NewsHub.API.Controllers;

using MediatR;
using Microsoft.AspNetCore.Mvc;
using NewsHub.Application.Common.Interfaces;
using NewsHub.Application.Common.Models;
using NewsHub.Application.Features.Tags.Queries.GetTrendingTags;
using NewsHub.Application.Features.Tags.Queries.SearchTags;

[ApiController]
[Route("api/v1/tags")]
public class TagsController(
    ISender mediator,
    ICorrelationIdProvider correlationIdProvider) : ControllerBase
{
    /// <summary>
    /// Lấy danh sách Top 10-15 thẻ dòng sự kiện nổi bật nhất trong 7 ngày qua (Public, Cache Redis 1h).
    /// </summary>
    [HttpGet("trending")]
    public async Task<IActionResult> GetTrendingTags(
        [FromQuery] int limit = 10,
        CancellationToken cancellationToken = default)
    {
        var correlationId = correlationIdProvider.GetCorrelationId();
        var result = await mediator.Send(new GetTrendingTagsQuery(limit), cancellationToken);

        return Ok(ApiResponseFactory.Success(result, correlationId));
    }

    /// <summary>
    /// Tìm kiếm autocomplete các thẻ dòng sự kiện hiện có trong hệ thống theo từ khóa hoặc slug.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> SearchTags(
        [FromQuery] string? q = null,
        [FromQuery] int limit = 10,
        CancellationToken cancellationToken = default)
    {
        var correlationId = correlationIdProvider.GetCorrelationId();
        var result = await mediator.Send(new SearchTagsQuery(q, limit), cancellationToken);

        return Ok(ApiResponseFactory.Success(result, correlationId));
    }
}
