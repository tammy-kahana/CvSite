using CvSite.Service;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();
builder.Services.Configure<GitHubOptions>(builder.Configuration.GetSection("GitHub"));
builder.Services.AddScoped<IGitHubService, GitHubService>();
builder.Services.AddMemoryCache();
builder.Services.Decorate<IGitHubService, CachedGitHubService>();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.MapGet("/portfolio", (IGitHubService gitHub) => gitHub.GetPortfolio());

app.MapGet("/repositories/search", (IGitHubService gitHub, string? name, string? language, string? userName) =>
    gitHub.SearchRepositories(name, language, userName));

app.Run();
