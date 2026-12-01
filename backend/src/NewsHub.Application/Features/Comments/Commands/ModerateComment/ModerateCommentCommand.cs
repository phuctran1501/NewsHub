namespace NewsHub.Application.Features.Comments.Commands.ModerateComment;

using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using NewsHub.Application.Common.Interfaces;
using NewsHub.Domain.Constants;
using NewsHub.Domain.Enums;
using NewsHub.Domain.Exceptions;

public sealed record ModerateCommentCommand(
    Guid CommentId,
    CommentModerationAction Action,
    string? Reason = null) : IRequest<Unit>;

public sealed class ModerateCommentCommandValidator : AbstractValidator<ModerateCommentCommand>
{
    public ModerateCommentCommandValidator()
    {
        RuleFor(x => x.CommentId)
            .NotEmpty().WithMessage("Định danh bình luận không được để trống.");

        RuleFor(x => x.Action)
            .IsInEnum().WithMessage("Hành động kiểm duyệt không hợp lệ.");

        When(x => !string.IsNullOrEmpty(x.Reason), () =>
        {
            RuleFor(x => x.Reason!)
                .MaximumLength(300).WithMessage("Lý do kiểm duyệt không được vượt quá 300 ký tự.");
        });
    }
}

public sealed class ModerateCommentCommandHandler(
    IApplicationDbContext dbContext,
    ICurrentUser currentUser) : IRequestHandler<ModerateCommentCommand, Unit>
{
    public async Task<Unit> Handle(
        ModerateCommentCommand request,
        CancellationToken cancellationToken)
    {
        if (!currentUser.IsAuthenticated || !currentUser.Id.HasValue)
        {
            throw new UnauthorizedException("Vui lòng đăng nhập để kiểm duyệt bình luận.", ErrorCodes.Unauthorized);
        }

        var userId = currentUser.Id.Value;

        var comment = await dbContext.Comments
            .Include(c => c.Article)
            .FirstOrDefaultAsync(c => c.Id == request.CommentId, cancellationToken);

        if (comment is null)
        {
            throw NotFoundException.WithErrorCode("Không tìm thấy bình luận yêu cầu.", ErrorCodes.CommentNotFound);
        }

        var isAdmin = currentUser.IsInRole(UserRole.Admin);
        var isCompanyOwner = false;

        if (!isAdmin && comment.Article?.CompanyId is Guid companyId)
        {
            isCompanyOwner = await dbContext.CompanyMembers
                .AnyAsync(
                    m => m.CompanyId == companyId &&
                         m.UserId == userId &&
                         m.Role == CompanyMemberRole.Owner,
                    cancellationToken);
        }

        if (!isAdmin && !isCompanyOwner)
        {
            throw new ForbiddenException(
                "Chỉ quản trị viên hoặc chủ tòa soạn sở hữu bài viết mới có quyền kiểm duyệt bình luận này.",
                ErrorCodes.CommentForbiddenModerate);
        }

        var now = DateTimeOffset.UtcNow;

        if (request.Action == CommentModerationAction.Approve)
        {
            comment.Status = CommentStatus.Visible;
            comment.ModerationReason = null;
        }
        else
        {
            comment.Status = CommentStatus.Hidden;
            comment.ModerationReason = string.IsNullOrWhiteSpace(request.Reason)
                ? "Bình luận đã bị ẩn do vi phạm tiêu chuẩn cộng đồng."
                : request.Reason.Trim();
        }

        comment.UpdatedAt = now;

        // Đóng các báo cáo Pending liên quan đến bình luận này
        var pendingReports = await dbContext.CommentReports
            .Where(r => r.CommentId == comment.Id && r.Status == ReportStatus.Pending)
            .ToListAsync(cancellationToken);

        foreach (var report in pendingReports)
        {
            report.Status = request.Action == CommentModerationAction.Approve
                ? ReportStatus.Dismissed
                : ReportStatus.Resolved;
            report.ResolvedAt = now;
            report.ResolvedBy = userId;
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        return Unit.Value;
    }
}
