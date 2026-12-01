namespace NewsHub.Application.Features.Comments.Commands.DeleteComment;

using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using NewsHub.Application.Common.Interfaces;
using NewsHub.Domain.Constants;
using NewsHub.Domain.Enums;
using NewsHub.Domain.Exceptions;

public sealed record DeleteCommentCommand(Guid CommentId) : IRequest<Unit>;

public sealed class DeleteCommentCommandValidator : AbstractValidator<DeleteCommentCommand>
{
    public DeleteCommentCommandValidator()
    {
        RuleFor(x => x.CommentId)
            .NotEmpty().WithMessage("Định danh bình luận không được để trống.");
    }
}

public sealed class DeleteCommentCommandHandler(
    IApplicationDbContext dbContext,
    ICurrentUser currentUser) : IRequestHandler<DeleteCommentCommand, Unit>
{
    public async Task<Unit> Handle(
        DeleteCommentCommand request,
        CancellationToken cancellationToken)
    {
        if (!currentUser.IsAuthenticated || !currentUser.Id.HasValue)
        {
            throw new UnauthorizedException("Vui lòng đăng nhập để xóa bình luận.", ErrorCodes.Unauthorized);
        }

        var userId = currentUser.Id.Value;

        var comment = await dbContext.Comments
            .Include(c => c.Article)
            .FirstOrDefaultAsync(c => c.Id == request.CommentId, cancellationToken);

        if (comment is null)
        {
            throw NotFoundException.WithErrorCode("Không tìm thấy bình luận yêu cầu.", ErrorCodes.CommentNotFound);
        }

        var isAuthor = comment.UserId == userId;
        var isAdmin = currentUser.IsInRole(UserRole.Admin);
        var isCompanyOwner = false;

        if (!isAuthor && !isAdmin && comment.Article?.CompanyId is Guid companyId)
        {
            isCompanyOwner = await dbContext.CompanyMembers
                .AnyAsync(
                    m => m.CompanyId == companyId &&
                         m.UserId == userId &&
                         m.Role == CompanyMemberRole.Owner,
                    cancellationToken);
        }

        if (!isAuthor && !isAdmin && !isCompanyOwner)
        {
            throw new ForbiddenException(
                "Bạn không có quyền xóa bình luận này.",
                ErrorCodes.CommentForbiddenDelete);
        }

        dbContext.Comments.Remove(comment);
        await dbContext.SaveChangesAsync(cancellationToken);

        return Unit.Value;
    }
}
