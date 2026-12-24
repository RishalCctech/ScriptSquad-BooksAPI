using System.Net;

namespace BooksApi.Tests;

public class StartupTests
{
    [Fact]
    public async Task Health_returns_200_when_the_database_works()
    {
        await using var factory = new ApiFactory();

        var response = await factory.CreateClient().GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Health_returns_503_when_the_database_is_missing()
    {
        await using var factory = new ApiFactory();
        var client = factory.CreateClient();
        factory.DeleteDatabase();

        var response = await client.GetAsync("/health");

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task Books_survive_a_restart()
    {
        await using var first = new ApiFactory();
        var created = await first.CreateClient().PostAsJsonAsync("/v1/books",
            new { title = "Dune", author = "Frank Herbert", publishedYear = 1965 });

        // A second copy of the API, started on the same database file.
        await using var second = first.WithWebHostBuilder(_ => { });
        var response = await second.CreateClient().GetAsync(created.Headers.Location);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }
}
