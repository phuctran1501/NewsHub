namespace NewsHub.API.Controllers;

using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using NewsHub.API.Extensions;
using NewsHub.Application.Common.Interfaces;
using NewsHub.Application.Common.Models;
using NewsHub.Application.Features.Admin.Commands.SubmitContactMessage;

public sealed record SubmitContactRequest(
    string Topic,
    string Subject,
    string Message,
    string? ContactEmail = null);

[ApiController]
[Route("api/v1/contact")]
public class ContactController(
    ISender mediator,
    ICorrelationIdProvider correlationIdProvider) : ControllerBase
{
    /// <summary>
    /// Gửi yêu cầu liên hệ / thắc mắc tới Ban Quản trị hệ thống NewsHub.
    /// </summary>
    [HttpPost]
    [AllowAnonymous]
    [EnableRateLimiting(RateLimitingExtensions.LoginPolicy)]
    public async Task<IActionResult> SubmitContact(
        [FromBody] SubmitContactRequest request,
        CancellationToken cancellationToken = default)
    {
        var correlationId = correlationIdProvider.GetCorrelationId();
        var command = new SubmitContactMessageCommand(
            request.Topic,
            request.Subject,
            request.Message,
            request.ContactEmail);

        var result = await mediator.Send(command, cancellationToken);
        return Created($"/api/v1/admin/contacts/{result.Id}", ApiResponseFactory.Success(result, correlationId));
    }
}
