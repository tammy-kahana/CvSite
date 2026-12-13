using System.Net;
using CvSite.Service.Models;
using Microsoft.Extensions.Options;
using Octokit;

namespace CvSite.Service;

public class GitHubService : IGitHubService
{
    private readonly GitHubClient _client;
    private readonly string _userName;

    public GitHubService(IOptions<GitHubOptions> options)
    {
        _userName = options.Value.UserName;
        _client = new GitHubClient(new ProductHeaderValue("CvSite"))
        {
            Credentials = new Credentials(options.Value.Token)
        };
    }

    public async Task<List<RepositoryInfo>> GetPortfolio()
    {
        var repositories = await _client.Repository.GetAllForUser(_userName);

        // לכל repository שולפים את הפרטים הנוספים במקביל, ולא אחד אחרי השני
        var tasks = repositories.Select(BuildRepositoryInfo);
        return (await Task.WhenAll(tasks)).ToList();
    }

    private async Task<RepositoryInfo> BuildRepositoryInfo(Repository repository)
    {
        // שלוש הקריאות לא תלויות זו בזו, ולכן יוצאות יחד
        var languagesTask = _client.Repository.GetAllLanguages(repository.Id);
        var lastCommitTask = GetLastCommitDate(repository.Id);
        var pullRequestsTask = _client.PullRequest.GetAllForRepository(
            repository.Id,
            new PullRequestRequest { State = ItemStateFilter.All });

        await Task.WhenAll(languagesTask, lastCommitTask, pullRequestsTask);

        var info = MapBasicInfo(repository);
        info.Languages = languagesTask.Result.Select(language => language.Name).ToList();
        info.LastCommitDate = lastCommitTask.Result;
        info.PullRequestsCount = pullRequestsTask.Result.Count;
        return info;
    }

    public async Task<List<RepositoryInfo>> SearchRepositories(string? name, string? language, string? userName)
    {
        var conditions = new List<string>();
        if (!string.IsNullOrWhiteSpace(name)) conditions.Add($"{name} in:name");
        if (!string.IsNullOrWhiteSpace(language)) conditions.Add($"language:\"{language}\"");
        if (!string.IsNullOrWhiteSpace(userName)) conditions.Add($"user:{userName}");

        // GitHub לא מאפשר חיפוש בלי אף קריטריון
        if (conditions.Count == 0)
        {
            return new List<RepositoryInfo>();
        }

        var result = await _client.Search.SearchRepo(new SearchRepositoriesRequest(string.Join(" ", conditions)));

        return result.Items.Select(repository =>
        {
            var info = MapBasicInfo(repository);
            if (repository.Language is not null)
            {
                info.Languages.Add(repository.Language);
            }
            return info;
        }).ToList();
    }

    public async Task<DateTimeOffset?> GetLastActivityDate()
    {
        // רק האירוע האחרון של המשתמש (push, יצירת repo וכו')
        var events = await _client.Activity.Events.GetAllUserPerformed(
            _userName,
            new ApiOptions { PageSize = 1, PageCount = 1 });

        return events.FirstOrDefault()?.CreatedAt;
    }

    // השדות שמגיעים ישר עם ה-repository, משותפים לפורטפוליו ולחיפוש
    private static RepositoryInfo MapBasicInfo(Repository repository) => new()
    {
        Name = repository.Name,
        Description = repository.Description,
        HtmlUrl = repository.HtmlUrl,
        Homepage = string.IsNullOrEmpty(repository.Homepage) ? null : repository.Homepage,
        Stars = repository.StargazersCount
    };

    private async Task<DateTimeOffset?> GetLastCommitDate(long repositoryId)
    {
        try
        {
            var commits = await _client.Repository.Commit.GetAll(
                repositoryId,
                new ApiOptions { PageSize = 1, PageCount = 1 });

            return commits.FirstOrDefault()?.Commit.Author.Date;
        }
        catch (ApiException ex) when (ex.StatusCode == HttpStatusCode.Conflict)
        {
            // repository ריק: GitHub מחזיר 409 כי אין בו קומיטים
            return null;
        }
    }
}
