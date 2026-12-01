namespace NewsHub.Application.Features.Tags.Constants;

public static class TagCacheKeys
{
    public static string Trending(int limit) => $"tags:trending:{limit}";
}
