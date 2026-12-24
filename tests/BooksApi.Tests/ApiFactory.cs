using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;

namespace BooksApi.Tests;

/// <summary>Starts the real API in memory with its own temporary database.</summary>
public class ApiFactory : WebApplicationFactory<Program>
{
    public string DatabasePath { get; } = Path.Combine(Path.GetTempPath(), $"books-test-{Guid.NewGuid():N}.db");

    protected override void ConfigureWebHost(IWebHostBuilder builder) => builder.UseSetting("DB_PATH", DatabasePath);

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
