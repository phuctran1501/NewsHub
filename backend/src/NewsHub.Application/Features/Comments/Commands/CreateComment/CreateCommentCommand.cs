namespace NewsHub.Application.Features.Comments.Commands.CreateComment;

using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using NewsHub.Application.Common.Interfaces;
using NewsHub.Application.Features.Comments.DTOs;
using NewsHub.Domain.Constants;
using NewsHub.Domain.Entities;
using NewsHub.Domain.Enums;
using NewsHub.Domain.Exceptions;

public sealed record CreateCommentCommand(
    Guid ArticleId,
    string Content,
    Guid? ParentCommentId = null) : IRequest<CommentDto>;

public sealed class CreateCommentCommandValidator : AbstractValidator<CreateCommentCommand>
{
    public CreateCommentCommandValidator()
    {
        RuleFor(x => x.ArticleId)
            .NotEmpty().WithMessage("Định danh bài viết không được để trống.");

        RuleFor(x => x.Content)
            .NotEmpty().WithMessage("Nội dung bình luận không được để trống.")
            .Must(c => !string.IsNullOrWhiteSpace(c) && c.Trim().Length is >= 2 and <= 2000)
            .WithMessage("Nội dung bình luận phải có độ dài từ 2 đến 2000 ký tự.");
    }
}

public sealed class CreateCommentCommandHandler(
    IApplicationDbContext dbContext,
    ICurrentUser currentUser,
    ICommentProfanityFilter profanityFilter) : IRequestHandler<CreateCommentCommand, CommentDto>
{
    public async Task<CommentDto> Handle(
        CreateCommentCommand request,
        CancellationToken cancellationToken)
    {
        if (!currentUser.IsAuthenticated || !currentUser.Id.HasValue)
        {
            throw new UnauthorizedException("Vui lòng đăng nhập để tham gia bình luận.", ErrorCodes.Unauthorized);
        }

        var userId = currentUser.Id.Value;
        var author = await dbContext.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);

        if (author is null)
        {
            throw NotFoundException.WithErrorCode("Không tìm thấy thông tin tài khoản.", ErrorCodes.UserNotFound);
        }

        if (!author.IsActive)
        {
            throw new ForbiddenException("Tài khoản của bạn đã bị khóa và không thể gửi bình luận.", ErrorCodes.AuthAccountLocked);
        }

        var article = await dbContext.Articles
            .AsNoTracking()
            .FirstOrDefaultAsync(a => a.Id == request.ArticleId, cancellationToken);

        if (article is null)
        {
            throw NotFoundException.WithErrorCode("Không tìm thấy bài viết yêu cầu.", ErrorCodes.ArticleNotFound);
        }

        if (article.Status != ArticleStatus.Published)
        {
            throw new BadRequestException("Chỉ có thể bình luận trên các bài viết đã xuất bản.", ErrorCodes.ArticleNotPublished);
        }

        // Kiểm tra bình luận cha nếu là câu trả lời (chỉ cho phép phân cấp tối đa 2 tầng)
        if (request.ParentCommentId.HasValue)
        {
            var parentComment = await dbContext.Comments
                .AsNoTracking()
                .FirstOrDefaultAsync(
                    c => c.Id == request.ParentCommentId.Value && c.ArticleId == request.ArticleId,
                    cancellationToken);

            if (parentComment is null || parentComment.Status != CommentStatus.Visible)
            {
                throw NotFoundException.WithErrorCode("Không tìm thấy bình luận gốc để trả lời.", ErrorCodes.CommentNotFound);
            }

            if (parentComment.ParentCommentId.HasValue)
            {
                throw new BadRequestException(
                    "Hệ thống chỉ hỗ trợ trả lời bình luận tối đa 2 cấp (cha - con).",
                    ErrorCodes.CommentMaxDepthExceeded);
            }
        }

        var cleanContent = request.Content.Trim();
        var profanityResult = profanityFilter.Check(cleanContent);

        var now = DateTimeOffset.UtcNow;
        var comment = new Comment
        {
            Id = Guid.CreateVersion7(),
            ArticleId = request.ArticleId,
            UserId = userId,
            ParentCommentId = request.ParentCommentId,
            Content = cleanContent,
            Status = profanityResult.IsFlagged ? CommentStatus.PendingModeration : CommentStatus.Visible,
            ModerationReason = profanityResult.IsFlagged ? profanityResult.Reason : null,
            ReportCount = 0,
            CreatedAt = now
        };

        dbContext.Comments.Add(comment);
        await dbContext.SaveChangesAsync(cancellationToken);

        return new CommentDto(
            comment.Id,
            comment.ArticleId,
            comment.ParentCommentId,
            comment.Content,
            comment.Status.ToString(),
            comment.ModerationReason,
            comment.ReportCount,
            new CommentAuthorDto(author.Id, author.FullName, author.AvatarUrl),
            comment.CreatedAt,
            comment.UpdatedAt,
            []);
    }
}
