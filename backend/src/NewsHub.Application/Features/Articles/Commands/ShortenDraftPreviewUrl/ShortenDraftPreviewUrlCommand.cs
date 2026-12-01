namespace NewsHub.Application.Features.Articles.Commands.ShortenDraftPreviewUrl;

using System.Security.Cryptography;
using FluentValidation;
using MediatR;
using Microsoft.Extensions.Caching.Memory;
using NewsHub.Application.Common.Interfaces;
using NewsHub.Application.Features.Articles.Constants;
using NewsHub.Domain.Constants;
using NewsHub.Domain.Exceptions;

public sealed record ShortPreviewCacheEntry(string Token);

public sealed record ShortenDraftPreviewUrlResultDto(
    string? ShortCode,
    string? ShortPath);

public sealed record ShortenDraftPreviewUrlCommand(string Token) : IRequest<ShortenDraftPreviewUrlResultDto>;

public sealed class ShortenDraftPreviewUrlCommandValidator : AbstractValidator<ShortenDraftPreviewUrlCommand>
{
    public ShortenDraftPreviewUrlCommandValidator()
    {
        RuleFor(x => x.Token)
            .NotEmpty().WithMessage("Preview token không được để trống.");
    }
}

public sealed class ShortenDraftPreviewUrlCommandHandler(
    IDraftPreviewTokenService draftPreviewTokenService,
    ICacheService cacheService,
    IMemoryCache? memoryCache = null) : IRequestHandler<ShortenDraftPreviewUrlCommand, ShortenDraftPreviewUrlResultDto>
{
    private const string Alphabet = "ABCDEFGHJKLMNPQRSTUVWXYZabcdefghijkmnopqrstuvwxyz23456789";
    private const int ShortCodeLength = 8;
    private static readonly TimeSpan ShortLinkTtl = TimeSpan.FromHours(2);

    public async Task<ShortenDraftPreviewUrlResultDto> Handle(
        ShortenDraftPreviewUrlCommand request,
        CancellationToken cancellationToken)
    {
        var rawToken = request.Token.Trim();

        if (!draftPreviewTokenService.ValidatePreviewToken(rawToken, out _))
        {
            throw new UnauthorizedException(
                "Liên kết xem thử bài viết không hợp lệ hoặc đã hết hạn hiệu lực (2 giờ).",
                ErrorCodes.InvalidPreviewToken);
        }

        var shortCode = GenerateShortCode();
        var cacheKey = ArticleCacheKeys.DraftPreviewShort(shortCode);

        var savedToRedis = await cacheService.SetAsync(
            cacheKey,
            new ShortPreviewCacheEntry(rawToken),
            ShortLinkTtl,
            cancellationToken);

        var savedToMemory = false;
        if (memoryCache is not null)
        {
            memoryCache.Set(cacheKey, rawToken, ShortLinkTtl);
            savedToMemory = true;
        }

        if (!savedToRedis && !savedToMemory)
        {
            return new ShortenDraftPreviewUrlResultDto(null, null);
        }

        return new ShortenDraftPreviewUrlResultDto(shortCode, $"/p/{shortCode}");
    }

    private static string GenerateShortCode()
    {
        Span<char> buffer = stackalloc char[ShortCodeLength];
        RandomNumberGenerator.GetItems(Alphabet.AsSpan(), buffer);
        return new string(buffer);
    }
}
