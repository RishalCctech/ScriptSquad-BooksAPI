using System.Net;
using BooksApi.Auth;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;

namespace BooksApi.Tests;

/// <summary>Starts the real API in memory with its own temporary database.</summary>
public class ApiFactory : WebApplicationFactory<Program>
{
    public const string Username = "test-user";
    public const string Password = "test-password";

    public const string JwtSecret = "test-secret-that-is-at-least-32-characters";

    private static readonly string PasswordHash = DemoUser.HashPassword(Password);

    public string DatabasePath { get; } = Path.Combine(Path.GetTempPath(), $"books-test-{Guid.NewGuid():N}.db");

    protected override void ConfigureWebHost(IWebHostBuilder builder) => builder
        .UseSetting("DB_PATH", DatabasePath)
        .UseSetting("DEMO_USERNAME", Username)
        .UseSetting("DEMO_PASSWORD_HASH", PasswordHash)
        .UseSetting("JWT_SECRET", JwtSecret);

    /// <summary>Logs in. The client keeps the cookie and sends it with later requests.</summary>
    public static async Task LoginAsync(HttpClient client)
    {
        var response = await client.PostAsJsonAsync("/v1/auth/session/login",
            new { username = Username, password = Password });
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }

    public void DeleteDatabase()
    {
        SqliteConnection.ClearAllPools(); // Windows cannot delete a file that is still open.
        File.Delete(DatabasePath);
    }

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        DeleteDatabase();
        GC.SuppressFinalize(this);
    }
}
