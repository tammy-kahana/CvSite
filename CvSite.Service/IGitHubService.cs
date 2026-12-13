using CvSite.Service.Models;

namespace CvSite.Service;

public interface IGitHubService
{
    Task<List<RepositoryInfo>> GetPortfolio();
    Task<List<RepositoryInfo>> SearchRepositories(string? name, string? language, string? userName);
    Task<DateTimeOffset?> GetLastActivityDate();
}
