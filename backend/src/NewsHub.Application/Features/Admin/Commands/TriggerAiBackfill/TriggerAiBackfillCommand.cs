namespace NewsHub.Application.Features.Admin.Commands.TriggerAiBackfill;

using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using NewsHub.Application.Common.Interfaces;
using NewsHub.Domain.Constants;
using NewsHub.Domain.Enums;
using NewsHub.Domain.Exceptions;

public sealed record TriggerAiBackfillResultDto(
    string? JobId,
    int BatchSize,
    int MissingSummariesCount,
    int MissingEmbeddingsCount,
    string Message);

public sealed record TriggerAiBackfillCommand(int BatchSize = 10) : IRequest<TriggerAiBackfillResultDto>;

public sealed class TriggerAiBackfillCommandValidator : AbstractValidator<TriggerAiBackfillCommand>
{
    public TriggerAiBackfillCommandValidator()
    {
        RuleFor(x => x.BatchSize)
            .InclusiveBetween(1, 20)
            .WithMessage("Kích thước lô backfill phải từ 1 đến 20 bài viết để đảm bảo quota Gemini AI.");
    }
}

public sealed class TriggerAiBackfillCommandHandler(
    IApplicationDbContext dbContext,
    IBackgroundJobService backgroundJobService,
    ICurrentUser currentUser) : IRequestHandler<TriggerAiBackfillCommand, TriggerAiBackfillResultDto>
{
    public async Task<TriggerAiBackfillResultDto> Handle(
        TriggerAiBackfillCommand request,
        CancellationToken cancellationToken)
    {
        if (!currentUser.IsAuthenticated)
        {
            throw new UnauthorizedException("Vui lòng đăng nhập để tiếp tục.", ErrorCodes.Unauthorized);
        }

        if (!currentUser.IsInRole(UserRole.Admin))
        {
            throw new ForbiddenException("Chỉ quản trị viên mới có quyền kích hoạt backfill dữ liệu AI.", ErrorCodes.PermissionDenied);
        }

        var missingSummariesCount = await dbContext.Articles
            .AsNoTracking()
            .CountAsync(a => a.Status == ArticleStatus.Published &&
                             !dbContext.AiSummaries.Any(s => s.ArticleId == a.Id), cancellationToken);

        var missingEmbeddingsCount = await dbContext.Articles
            .AsNoTracking()
            .CountAsync(a => a.Status == ArticleStatus.Published &&
                             !dbContext.ArticleEmbeddings.Any(e => e.ArticleId == a.Id), cancellationToken);

        if (missingSummariesCount == 0 && missingEmbeddingsCount == 0)
        {
            return new TriggerAiBackfillResultDto(
                null,
                request.BatchSize,
                0,
                0,
                "Toàn bộ bài viết đã xuất bản đều đã có đủ tóm tắt AI và vector tìm kiếm.");
        }

        var batchSize = request.BatchSize;
        var jobId = backgroundJobService.Enqueue<IAiBackgroundJobs>(
            job => job.BackfillMissingArticleAiAsync(batchSize, CancellationToken.None));

        return new TriggerAiBackfillResultDto(
            jobId,
            batchSize,
            missingSummariesCount,
            missingEmbeddingsCount,
            $"Đã đưa tác vụ sinh bù AI (lô {batchSize} bài) vào hàng đợi Hangfire.");
    }
}
