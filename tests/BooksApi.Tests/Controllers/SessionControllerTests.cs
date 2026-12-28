using System.Net;

namespace BooksApi.Tests.Controllers;

public class SessionControllerTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private const string Login = "/v1/auth/session/login";
    private const string Logout = "/v1/auth/session/logout";

    private readonly HttpClient _client = factory.CreateClient();

    private static Task<HttpResponseMessage> CreateBookAsync(HttpClient client) =>
        client.PostAsJsonAsync("/v1/books", new { title = "Dune", author = "Frank Herbert", publishedYear = 1965 });

    private static void AssertUnauthorized(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task Create_works_only_between_login_and_logout()
    {
        AssertUnauthorized(await CreateBookAsync(_client));

        await ApiFactory.LoginAsync(_client);
        Assert.Equal(HttpStatusCode.Created, (await CreateBookAsync(_client)).StatusCode);

        Assert.Equal(HttpStatusCode.NoContent, (await _client.PostAsync(Logout, null)).StatusCode);
        AssertUnauthorized(await CreateBookAsync(_client));
    }

    [Fact]
    public async Task Update_and_delete_return_401_without_login()
    {
        AssertUnauthorized(await _client.PutAsJsonAsync("/v1/books/1", new { }));
        AssertUnauthorized(await _client.DeleteAsync("/v1/books/1"));
    }

    [Fact]
    public async Task Reading_needs_no_login() =>
        Assert.Equal(HttpStatusCode.OK, (await _client.GetAsync("/v1/books")).StatusCode);

    [Theory]
    [InlineData(ApiFactory.Username, "wrong")]
    [InlineData("wrong", ApiFactory.Password)]
    public async Task Login_returns_401_and_no_cookie_for_wrong_details(string username, string password)
    {
        var response = await _client.PostAsJsonAsync(Login, new { username, password });

        AssertUnauthorized(response);
        Assert.False(response.Headers.Contains("Set-Cookie"));
    }

    [Fact]
    public async Task Login_returns_400_when_the_password_is_missing()
    {
        var response = await _client.PostAsJsonAsync(Login, new { username = ApiFactory.Username });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Cookie_is_protected_and_a_copy_stops_working_after_logout()
    {
        var login = await _client.PostAsJsonAsync(Login,
            new { username = ApiFactory.Username, password = ApiFactory.Password });
        var cookie = Assert.Single(login.Headers.GetValues("Set-Cookie"));
        Assert.Contains("httponly", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("samesite=strict", cookie, StringComparison.OrdinalIgnoreCase);

        // Someone who copied the cookie. Logging out elsewhere must stop them too.
        var copy = factory.CreateClient();
        copy.DefaultRequestHeaders.Add("Cookie", cookie.Split(';')[0]);
        Assert.Equal(HttpStatusCode.Created, (await CreateBookAsync(copy)).StatusCode);

        await _client.PostAsync(Logout, null);

        AssertUnauthorized(await CreateBookAsync(copy));
    }
}
