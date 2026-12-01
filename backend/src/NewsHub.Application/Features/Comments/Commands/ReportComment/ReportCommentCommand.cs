namespace NewsHub.Application.Features.Comments.Commands.ReportComment;

using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using NewsHub.Application.Common.Interfaces;
using NewsHub.Domain.Constants;
using NewsHub.Domain.Entities;
using NewsHub.Domain.Enums;
using NewsHub.Domain.Exceptions;

public sealed record ReportCommentCommand(
    Guid CommentId,
    ReportReason Reason,
    string? Details = null) : IRequest<Unit>;

public sealed class ReportCommentCommandValidator : AbstractValidator<ReportCommentCommand>
{
    public ReportCommentCommandValidator()
    {
        RuleFor(x => x.CommentId)
            .NotEmpty().WithMessage("Định danh bình luận không được để trống.");

        RuleFor(x => x.Reason)
            .IsInEnum().WithMessage("Lý do báo cáo bình luận không hợp lệ.");

        When(x => !string.IsNullOrEmpty(x.Details), () =>
        {
            RuleFor(x => x.Details!)
                .MaximumLength(500).WithMessage("Chi tiết báo cáo không được vượt quá 500 ký tự.");
        });
    }
}

public sealed class ReportCommentCommandHandler(
    IApplicationDbContext dbContext,
    ICurrentUser currentUser) : IRequestHandler<ReportCommentCommand, Unit>
{
    private const int AutoModerationReportThreshold = 3;

    public async Task<Unit> Handle(
        ReportCommentCommand request,
        CancellationToken cancellationToken)
    {
        if (!currentUser.IsAuthenticated || !currentUser.Id.HasValue)
        {
            throw new UnauthorizedException("Vui lòng đăng nhập để báo cáo bình luận vi phạm.", ErrorCodes.Unauthorized);
        }

        var userId = currentUser.Id.Value;

        var comment = await dbContext.Comments
            .FirstOrDefaultAsync(c => c.Id == request.CommentId, cancellationToken);

        if (comment is null || comment.Status != CommentStatus.Visible)
        {
            throw NotFoundException.WithErrorCode("Không tìm thấy bình luận yêu cầu.", ErrorCodes.CommentNotFound);
        }

        if (comment.UserId == userId)
        {
            throw new BadRequestException("Bạn không thể tự báo cáo bình luận của chính mình.", ErrorCodes.CannotReportOwnComment);
        }

        var alreadyReported = await dbContext.CommentReports
            .AnyAsync(
                r => r.CommentId == request.CommentId &&
                     r.ReporterId == userId &&
                     r.Status == ReportStatus.Pending,
                cancellationToken);

        if (alreadyReported)
        {
            throw new ConflictException(
                "Bạn đã gửi báo cáo cho bình luận này và đang chờ xử lý.",
                ErrorCodes.CommentReportAlreadySubmitted);
        }

        var pendingReportCount = await dbContext.CommentReports
            .CountAsync(
                r => r.CommentId == request.CommentId && r.Status == ReportStatus.Pending,
                cancellationToken);

        var report = new CommentReport
        {
            Id = Guid.CreateVersion7(),
            CommentId = comment.Id,
            ReporterId = userId,
            Reason = request.Reason,
            Details = string.IsNullOrWhiteSpace(request.Details) ? null : request.Details.Trim(),
            Status = ReportStatus.Pending,
            CreatedAt = DateTimeOffset.UtcNow
        };

        dbContext.CommentReports.Add(report);
        comment.ReportCount += 1;

        var totalPendingReports = pendingReportCount + 1;
        if (totalPendingReports >= AutoModerationReportThreshold)
        {
            comment.Status = CommentStatus.PendingModeration;
            comment.ModerationReason = $"Bình luận nhận được {totalPendingReports} báo cáo từ độc giả và đã được tạm ẩn chờ kiểm duyệt.";
            comment.UpdatedAt = DateTimeOffset.UtcNow;
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        return Unit.Value;
    }
}
