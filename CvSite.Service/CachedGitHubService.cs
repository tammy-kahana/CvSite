using CvSite.Service.Models;
using Microsoft.Extensions.Caching.Memory;
using Octokit;

namespace CvSite.Service;

// עוטפת את GitHubService ומוסיפה Cache לפורטפוליו בלבד
public class CachedGitHubService : IGitHubService
{
    private const string PortfolioCacheKey = "portfolio";

    // רשת ביטחון: גם בלי פעילות חדשה, המידע מתרענן לפחות כל 5 דקות
    private static readonly TimeSpan CacheDuration = TimeSpan.FromMinutes(5);

    private readonly IGitHubService _inner;
    private readonly IMemoryCache _cache;

    public CachedGitHubService(IGitHubService inner, IMemoryCache cache)
    {
        _inner = inner;
        _cache = cache;
    }

    public async Task<List<RepositoryInfo>> GetPortfolio()
    {
        if (_cache.TryGetValue(PortfolioCacheKey, out PortfolioCacheEntry? cached) && cached is not null)
        {
            try
            {
                var lastActivity = await _inner.GetLastActivityDate();
                if (lastActivity is null || lastActivity <= cached.FetchedAt)
                {
                    return cached.Portfolio;
                }
            }
            catch (Exception ex) when (ex is ApiException or HttpRequestException)
            {
                // GitHub לא זמין לבדיקה: עדיף להחזיר את המידע השמור מאשר להיכשל
                return cached.Portfolio;
            }
        }

        // השעה נלקחת לפני השליפה, כדי שפעילות שקרתה בזמן השליפה תזוהה בפעם הבאה
        var fetchedAt = DateTimeOffset.UtcNow;
        var portfolio = await _inner.GetPortfolio();
        _cache.Set(PortfolioCacheKey, new PortfolioCacheEntry(portfolio, fetchedAt), CacheDuration);
        return portfolio;
    }

    // החיפוש והבדיקה עוברים ישירות, בלי Cache
    public Task<List<RepositoryInfo>> SearchRepositories(string? name, string? language, string? userName) =>
        _inner.SearchRepositories(name, language, userName);

    public Task<DateTimeOffset?> GetLastActivityDate() => _inner.GetLastActivityDate();

    private record PortfolioCacheEntry(List<RepositoryInfo> Portfolio, DateTimeOffset FetchedAt);
}
