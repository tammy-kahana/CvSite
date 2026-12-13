using CvSite.Service;
using CvSite.Service.Models;
using Microsoft.AspNetCore.Mvc;

namespace CvSite.Api.Controllers;

[ApiController]
[Route("api/github")]
public class GitHubController : ControllerBase
{
    private readonly IGitHubService _gitHub;

    public GitHubController(IGitHubService gitHub)
    {
        _gitHub = gitHub;
    }

    [HttpGet("portfolio")]
    public Task<List<RepositoryInfo>> GetPortfolio() => _gitHub.GetPortfolio();

    [HttpGet("search")]
    public Task<List<RepositoryInfo>> SearchRepositories(
        [FromQuery] string? name,
        [FromQuery] string? language,
        [FromQuery] string? userName) =>
        _gitHub.SearchRepositories(name, language, userName);
}
