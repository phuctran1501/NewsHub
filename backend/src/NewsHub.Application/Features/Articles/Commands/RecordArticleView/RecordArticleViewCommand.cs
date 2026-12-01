namespace NewsHub.Application.Features.Articles.Commands.RecordArticleView;

using System.Security.Cryptography;
using System.Text;
using MediatR;
using Microsoft.Extensions.Logging;
using NewsHub.Application.Common.Interfaces;
using NewsHub.Application.Features.Articles.Constants;

public sealed record RecordArticleViewCommand(Guid ArticleId) : IRequest<Unit>;

public sealed class RecordArticleViewCommandHandler(
    ICacheService cacheService,
    ICurrentUser currentUser,
    ILogger<RecordArticleViewCommandHandler> logger) : IRequestHandler<RecordArticleViewCommand, Unit>
{
    private static readonly TimeSpan ViewDebounceWindow = TimeSpan.FromMinutes(30);

    public async Task<Unit> Handle(
        RecordArticleViewCommand request,
        CancellationToken cancellationToken)
    {
        try
        {
            var fingerprint = BuildViewerFingerprint(currentUser);
            if (!string.IsNullOrEmpty(fingerprint))
            {
                var debounceKey = ArticleCacheKeys.ViewDebounce(request.ArticleId, fingerprint);
                var isFirstViewInWindow = await cacheService.SetIfNotExistsAsync(
                    debounceKey,
                    "1",
                    ViewDebounceWindow,
                    cancellationToken);

                if (!isFirstViewInWindow)
                {
                    return Unit.Value;
                }
            }

            var bufferKey = ArticleCacheKeys.ViewsBuffer(request.ArticleId);
            await cacheService.IncrementAsync(bufferKey, cancellationToken: cancellationToken);
            await cacheService.AddToSetAsync(ArticleCacheKeys.DirtyViewsSet, request.ArticleId.ToString(), cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Lỗi khi ghi nhận view đệm cho ArticleId: {ArticleId}", request.ArticleId);
        }

        return Unit.Value;
    }

    public static string? BuildViewerFingerprint(ICurrentUser user)
    {
        if (user.IsAuthenticated && user.Id.HasValue)
        {
            return $"u:{user.Id.Value:N}";
        }

        if (!string.IsNullOrWhiteSpace(user.IpAddress))
        {
            var normalizedIp = user.IpAddress.Trim();
            var hashBytes = SHA256.HashData(Encoding.UTF8.GetBytes(normalizedIp));
            var shortHash = Convert.ToHexString(hashBytes, 0, 8).ToLowerInvariant();
            return $"ip:{shortHash}";
        }

        return null;
    }
}
