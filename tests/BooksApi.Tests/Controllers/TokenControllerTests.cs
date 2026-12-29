using System.Net;
using System.Net.Http.Headers;
using System.Text;
using BooksApi.Auth;
using BooksApi.DTOs;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace BooksApi.Tests.Controllers;

public class TokenControllerTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private const string TokenUrl = "/v1/auth/token";

    private readonly HttpClient _client = factory.CreateClient();

    private async Task<TokenResponse> GetTokenAsync()
    {
        var response = await _client.PostAsJsonAsync(TokenUrl,
            new { username = ApiFactory.Username, password = ApiFactory.Password });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True(response.Headers.CacheControl?.NoStore);
        return (await response.Content.ReadFromJsonAsync<TokenResponse>())!;
    }

    private async Task<HttpResponseMessage> CreateBookAsync(string? token)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/v1/books")
        {
            Content = JsonContent.Create(new { title = "Dune", author = "Frank Herbert", publishedYear = 1965 })
        };
        if (token is not null)
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }

        return await _client.SendAsync(request);
    }

    private static void AssertUnauthorized(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task Valid_token_can_create_a_book()
    {
        var token = await GetTokenAsync();

        Assert.Equal("Bearer", token.TokenType);
        Assert.Equal(900, token.ExpiresIn);
        Assert.Equal(HttpStatusCode.Created, (await CreateBookAsync(token.AccessToken)).StatusCode);
    }

    [Fact]
    public async Task Missing_token_gives_401() => AssertUnauthorized(await CreateBookAsync(null));

    [Fact]
    public async Task Token_with_changed_contents_gives_401()
    {
        var parts = (await GetTokenAsync()).AccessToken.Split('.');
        var payload = Base64UrlEncoder.Decode(parts[1]).Replace(ApiFactory.Username, "someone-else");

        AssertUnauthorized(await CreateBookAsync($"{parts[0]}.{Base64UrlEncoder.Encode(payload)}.{parts[2]}"));
    }

    [Theory]
    [InlineData(14, HttpStatusCode.Created)]
    [InlineData(16, HttpStatusCode.Unauthorized)]
    public async Task Token_works_for_15_minutes(int minutesOld, HttpStatusCode expected)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection([new("JWT_SECRET", ApiFactory.JwtSecret)]).Build();
        var past = new FixedTime(DateTimeOffset.UtcNow.AddMinutes(-minutesOld));

        var token = new JwtTokenService(configuration, past).CreateToken(ApiFactory.Username);

        Assert.Equal(expected, (await CreateBookAsync(token)).StatusCode);
    }

    [Theory]
    [InlineData("another-secret-that-is-at-least-32-characters", JwtTokenService.Issuer, JwtTokenService.Audience)]
    [InlineData(ApiFactory.JwtSecret, "another-issuer", JwtTokenService.Audience)]
    [InlineData(ApiFactory.JwtSecret, JwtTokenService.Issuer, "another-api")]
    [InlineData(null, JwtTokenService.Issuer, JwtTokenService.Audience)] // Not signed at all.
    public async Task Token_made_by_or_for_someone_else_gives_401(string? secret, string issuer, string audience)
    {
        var token = new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = issuer,
            Audience = audience,
            Expires = DateTime.UtcNow.AddMinutes(5),
            SigningCredentials = secret is null
                ? null
                : new SigningCredentials(
                    new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secret)), SecurityAlgorithms.HmacSha256)
        });

        AssertUnauthorized(await CreateBookAsync(token));
    }

    [Fact]
    public async Task Bad_token_gives_401_even_with_a_valid_cookie()
    {
        await ApiFactory.LoginAsync(_client);

        Assert.Equal(HttpStatusCode.Created, (await CreateBookAsync(null)).StatusCode);
        AssertUnauthorized(await CreateBookAsync("not-a-token"));
    }

    [Theory]
    [InlineData(ApiFactory.Username, "wrong")]
    [InlineData("wrong", ApiFactory.Password)]
    public async Task Wrong_details_give_401(string username, string password) =>
        AssertUnauthorized(await _client.PostAsJsonAsync(TokenUrl, new { username, password }));

    private class FixedTime(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}
