namespace NewsHub.API.Controllers;

using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using NewsHub.API.Extensions;
using NewsHub.Application.Common.Interfaces;
using NewsHub.Application.Common.Models;
using NewsHub.Application.Features.Comments.Commands.DeleteComment;
using NewsHub.Application.Features.Comments.Commands.ModerateComment;
using NewsHub.Application.Features.Comments.Commands.ReportComment;
using NewsHub.Application.Features.Comments.DTOs;
using NewsHub.Application.Features.Comments.Queries.GetModerationComments;
using NewsHub.Domain.Enums;

[ApiController]
[Route("api/v1/comments")]
public class CommentsController(
    ISender mediator,
    ICorrelationIdProvider correlationIdProvider) : ControllerBase
{
    /// <summary>
    /// Lấy danh sách bình luận chờ kiểm duyệt hoặc bị độc giả báo cáo (Admin xem toàn hệ thống, Owner xem theo tòa soạn mình quản lý).
    /// </summary>
    [HttpGet("moderation")]
    [Authorize(Roles = "Journalist,Admin")]
    public async Task<IActionResult> GetModerationComments(
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 15,
        [FromQuery] CommentStatus? status = null,
        [FromQuery] Guid? companyId = null,
        CancellationToken cancellationToken = default)
    {
        var correlationId = correlationIdProvider.GetCorrelationId();
        var result = await mediator.Send(
            new GetModerationCommentsQuery(pageNumber, pageSize, status, companyId),
            cancellationToken);

        return Ok(ApiResponseFactory.Paged(result, correlationId));
    }

    /// <summary>
    /// Duyệt hiển thị (Approve) hoặc ẩn bình luận vi phạm (Hide) cho Admin hoặc Chủ tòa soạn sở hữu bài viết.
    /// </summary>
    [HttpPatch("{commentId:guid}/moderate")]
    [Authorize(Roles = "Journalist,Admin")]
    public async Task<IActionResult> ModerateComment(
        [FromRoute] Guid commentId,
        [FromBody] ModerateCommentRequest request,
        CancellationToken cancellationToken = default)
    {
        var correlationId = correlationIdProvider.GetCorrelationId();
        await mediator.Send(
            new ModerateCommentCommand(commentId, request.Action, request.Reason),
            cancellationToken);

        var message = request.Action == CommentModerationAction.Approve
            ? "Đã duyệt hiển thị bình luận."
            : "Đã ẩn bình luận vi phạm.";

        return Ok(ApiResponseFactory.Success(new { message }, correlationId));
    }

    /// <summary>
    /// Độc giả đã đăng nhập gửi báo cáo bình luận xấu/spam (Giới hạn: 5 req/phút).
    /// </summary>
    [HttpPost("{commentId:guid}/report")]
    [Authorize]
    [EnableRateLimiting(RateLimitingExtensions.CommentCreatePolicy)]
    public async Task<IActionResult> ReportComment(
        [FromRoute] Guid commentId,
        [FromBody] ReportCommentRequest request,
        CancellationToken cancellationToken = default)
    {
        var correlationId = correlationIdProvider.GetCorrelationId();
        await mediator.Send(
            new ReportCommentCommand(commentId, request.Reason, request.Details),
            cancellationToken);

        return Ok(ApiResponseFactory.Success(
            new { message = "Đã gửi báo cáo bình luận vi phạm. Ban biên tập sẽ xem xét xử lý." },
            correlationId));
    }

    /// <summary>
    /// Xóa bình luận (tác giả tự xóa, hoặc Admin / Chủ tòa soạn sở hữu bài viết xóa bình luận vi phạm).
    /// </summary>
    [HttpDelete("{commentId:guid}")]
    [Authorize]
    public async Task<IActionResult> DeleteComment(
        [FromRoute] Guid commentId,
        CancellationToken cancellationToken = default)
    {
        var correlationId = correlationIdProvider.GetCorrelationId();
        await mediator.Send(new DeleteCommentCommand(commentId), cancellationToken);

        return Ok(ApiResponseFactory.Success(new { message = "Đã xóa bình luận thành công." }, correlationId));
    }
}
