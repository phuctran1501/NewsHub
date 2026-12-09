namespace NewsHub.API.Controllers;

using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using NewsHub.API.Extensions;
using NewsHub.Application.Common.Interfaces;
using NewsHub.Application.Common.Models;
using NewsHub.Application.Features.Authors.Queries.GetPublicAuthorProfile;
using NewsHub.Application.Features.Authors.Queries.GetPublicAuthors;

[ApiController]
[Route("api/v1/authors")]
[AllowAnonymous]
public class AuthorsController(
    ISender mediator,
    ICorrelationIdProvider correlationIdProvider) : ControllerBase
{
    /// <summary>
    /// Danh bạ công khai các tác giả / nhà báo đang hoạt động (hỗ trợ tìm kiếm và phân trang).
    /// </summary>
    [HttpGet]
    [EnableRateLimiting(RateLimitingExtensions.PublicSearchPolicy)]
    public async Task<IActionResult> GetPublicAuthors(
        [FromQuery] string? searchTerm = null,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 12,
        CancellationToken cancellationToken = default)
    {
        var correlationId = correlationIdProvider.GetCorrelationId();
        var result = await mediator.Send(
            new GetPublicAuthorsQuery(searchTerm, pageNumber, pageSize),
            cancellationToken);

        return Ok(ApiResponseFactory.Paged(result, correlationId));
    }

    /// <summary>
    /// Xem hồ sơ công khai và thống kê tác nghiệp của một tác giả theo ID.
    /// </summary>
    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetPublicAuthorProfile(
        [FromRoute] Guid id,
        CancellationToken cancellationToken = default)
    {
        var correlationId = correlationIdProvider.GetCorrelationId();
        var result = await mediator.Send(new GetPublicAuthorProfileQuery(id), cancellationToken);

        return Ok(ApiResponseFactory.Success(result, correlationId));
    }
}
