using System.Net;
using System.Text;
using BooksApi.DTOs;
using BooksApi.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace BooksApi.Tests.Controllers;

public class BooksControllerTests(ApiFactory factory) : IClassFixture<ApiFactory>, IAsyncLifetime
{
    private const string MissingBook = "/v1/books/999999";

    private readonly HttpClient _client = factory.CreateClient();

    public Task InitializeAsync() => ApiFactory.LoginAsync(_client);

    public Task DisposeAsync() => Task.CompletedTask;

    private static object ValidBook(string title = "Dune") =>
        new { title, author = "Frank Herbert", isbn = "978-0441013593", publishedYear = 1965 };

    private async Task<BookResponse> CreateBookAsync()
    {
        var response = await _client.PostAsJsonAsync("/v1/books", ValidBook());
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<BookResponse>())!;
    }

    private static async Task<ProblemDetails> AssertProblemAsync(HttpResponseMessage response, HttpStatusCode expected)
    {
        Assert.Equal(expected, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var problem = (await response.Content.ReadFromJsonAsync<ProblemDetails>())!;
        Assert.Equal((int)expected, problem.Status);
        return problem;
    }

    [Fact]
    public async Task GetAll_returns_200_and_includes_a_created_book()
    {
        var book = await CreateBookAsync();

        var response = await _client.GetAsync("/v1/books");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains(book, (await response.Content.ReadFromJsonAsync<List<BookResponse>>())!);
    }

    [Fact]
    public async Task GetById_returns_200_and_the_book()
    {
        var book = await CreateBookAsync();

        var response = await _client.GetAsync($"/v1/books/{book.Id}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(book, await response.Content.ReadFromJsonAsync<BookResponse>());
    }

    [Fact]
    public async Task GetById_returns_404_for_a_missing_book() =>
        await AssertProblemAsync(await _client.GetAsync(MissingBook), HttpStatusCode.NotFound);

    [Fact]
    public async Task Create_returns_201_with_a_location_that_works()
    {
        var response = await _client.PostAsJsonAsync("/v1/books", ValidBook());

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var book = (await response.Content.ReadFromJsonAsync<BookResponse>())!;
        Assert.Equal(new BookResponse(book.Id, "Dune", "Frank Herbert", "978-0441013593", 1965), book);
        Assert.Equal($"/v1/books/{book.Id}", response.Headers.Location?.AbsolutePath);
        Assert.Equal(book, await _client.GetFromJsonAsync<BookResponse>(response.Headers.Location));
    }

    [Theory]
    [InlineData("""{"author":"A","publishedYear":2000}""")]
    [InlineData("""{"title":"   ","author":"A","publishedYear":2000}""")]
    [InlineData("""{"title":"T","publishedYear":2000}""")]
    [InlineData("""{"title":"T","author":"A"}""")]
    [InlineData("""{"title":"T","author":"A","publishedYear":0}""")]
    [InlineData("""{"title":"T","author":"A","publishedYear":9999}""")]
    [InlineData("""{"title":"T","author":"A","publishedYear":2000,"isbn":"123"}""")]
    [InlineData("""{"title":"T","author":"A","publishedYear":"abc"}""")]
    [InlineData("""{"title":""")]
    [InlineData("")]
    public async Task Create_returns_400_for_bad_input(string json)
    {
        var response = await _client.PostAsync("/v1/books", new StringContent(json, Encoding.UTF8, "application/json"));

        await AssertProblemAsync(response, HttpStatusCode.BadRequest);
        Assert.DoesNotContain("System.", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Update_returns_200_and_saves_the_change()
    {
        var book = await CreateBookAsync();

        var response = await _client.PutAsJsonAsync($"/v1/books/{book.Id}", ValidBook("Dune Messiah"));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var saved = await _client.GetFromJsonAsync<BookResponse>($"/v1/books/{book.Id}");
        Assert.Equal(book with { Title = "Dune Messiah" }, saved);
    }

    [Fact]
    public async Task Update_returns_400_for_bad_input()
    {
        var book = await CreateBookAsync();

        var response = await _client.PutAsJsonAsync($"/v1/books/{book.Id}", new { title = "" });

        await AssertProblemAsync(response, HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Update_returns_404_for_a_missing_book() =>
        await AssertProblemAsync(await _client.PutAsJsonAsync(MissingBook, ValidBook()), HttpStatusCode.NotFound);

    [Fact]
    public async Task Delete_returns_204_and_removes_the_book()
    {
        var book = await CreateBookAsync();

        var response = await _client.DeleteAsync($"/v1/books/{book.Id}");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _client.GetAsync($"/v1/books/{book.Id}")).StatusCode);
    }

    [Fact]
    public async Task Delete_returns_404_for_a_missing_book() =>
        await AssertProblemAsync(await _client.DeleteAsync(MissingBook), HttpStatusCode.NotFound);

    [Fact]
    public async Task Unknown_url_returns_404_in_the_same_format() =>
        await AssertProblemAsync(await _client.GetAsync("/nothing-here"), HttpStatusCode.NotFound);

    [Fact]
    public async Task Unexpected_error_returns_500_without_internal_details()
    {
        await using var broken = factory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
            services.AddScoped<IBookService>(_ => throw new InvalidOperationException("secret detail"))));

        var response = await broken.CreateClient().GetAsync("/v1/books");

        await AssertProblemAsync(response, HttpStatusCode.InternalServerError);
        Assert.DoesNotContain("secret detail", await response.Content.ReadAsStringAsync());
    }
}
