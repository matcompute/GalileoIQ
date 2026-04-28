using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;

namespace GalileoIQ.Api.Tests;

public class ApplicationSmokeTests : IDisposable
{
    private readonly string _dataDirectory;
    private readonly WebApplicationFactory<Program> _factory;

    public ApplicationSmokeTests()
    {
        _dataDirectory = Path.Combine(Path.GetTempPath(), "galileoiq-tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_dataDirectory);

        _factory = new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder =>
            {
                builder.ConfigureAppConfiguration((_, config) =>
                {
                    config.AddInMemoryCollection(new Dictionary<string, string?>
                    {
                        ["DataDirectory"] = _dataDirectory
                    });
                });
            });
    }

    [Fact]
    public async Task Health_Endpoint_Returns_Ok()
    {
        var client = _factory.CreateClient();
        var response = await client.GetAsync("/api/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Login_And_Dashboard_Return_Data()
    {
        var client = _factory.CreateClient();
        var session = await LoginAsync(client, "admin@galileoiq.io");

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", session.Token);

        var dashboardResponse = await client.GetAsync("/api/dashboard/summary");
        dashboardResponse.EnsureSuccessStatusCode();

        var dashboard = await dashboardResponse.Content.ReadFromJsonAsync<DashboardSummaryResponse>();
        Assert.NotNull(dashboard);
        Assert.True(dashboard!.TotalDocuments >= 5);
        Assert.True(dashboard.HighRiskDocuments >= 1);
    }

    [Fact]
    public async Task Search_Returns_Northwind_Renewal_Result()
    {
        var client = _factory.CreateClient();
        var session = await LoginAsync(client, "analyst@galileoiq.io");

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", session.Token);

        var response = await client.GetAsync("/api/search?query=renewal%20notice%20window");
        response.EnsureSuccessStatusCode();

        var results = await response.Content.ReadFromJsonAsync<List<SearchResultResponse>>();
        Assert.NotNull(results);
        Assert.Contains(results!, item => item.Title.Contains("Northwind Logistics"));
    }

    [Fact]
    public async Task Ask_Returns_Citations()
    {
        var client = _factory.CreateClient();
        var session = await LoginAsync(client, "executive@galileoiq.io");

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", session.Token);

        var documentsResponse = await client.GetAsync("/api/documents?query=Northwind");
        documentsResponse.EnsureSuccessStatusCode();
        var documents = await documentsResponse.Content.ReadFromJsonAsync<List<DocumentListItemResponse>>();
        var northwind = Assert.Single(documents!.Where(item => item.Title.Contains("Northwind Logistics")));

        var askResponse = await client.PostAsJsonAsync($"/api/documents/{northwind.Id}/ask", new
        {
            question = "What is the renewal notice period and are there liability concerns?"
        });

        askResponse.EnsureSuccessStatusCode();
        var answer = await askResponse.Content.ReadFromJsonAsync<AskAnswerResponse>();

        Assert.NotNull(answer);
        Assert.Contains("Renewal Notice", answer!.Answer);
        Assert.NotEmpty(answer.Citations);
    }

    public void Dispose()
    {
        _factory.Dispose();

        if (Directory.Exists(_dataDirectory))
        {
            Directory.Delete(_dataDirectory, true);
        }
    }

    private static async Task<AuthSessionResponse> LoginAsync(HttpClient client, string email)
    {
        var response = await client.PostAsJsonAsync("/api/auth/login", new
        {
            email,
            password = "GalileoIQ123!"
        });

        response.EnsureSuccessStatusCode();
        var session = await response.Content.ReadFromJsonAsync<AuthSessionResponse>();
        Assert.NotNull(session);
        Assert.False(string.IsNullOrWhiteSpace(session!.Token));
        return session;
    }

    private sealed class AuthSessionResponse
    {
        public string Token { get; set; } = string.Empty;
    }

    private sealed class DashboardSummaryResponse
    {
        public int TotalDocuments { get; set; }
        public int HighRiskDocuments { get; set; }
    }

    private sealed class SearchResultResponse
    {
        public string Title { get; set; } = string.Empty;
    }

    private sealed class DocumentListItemResponse
    {
        public Guid Id { get; set; }
        public string Title { get; set; } = string.Empty;
    }

    private sealed class AskAnswerResponse
    {
        public string Answer { get; set; } = string.Empty;
        public List<CitationResponse> Citations { get; set; } = new();
    }

    private sealed class CitationResponse
    {
        public string Snippet { get; set; } = string.Empty;
    }
}
