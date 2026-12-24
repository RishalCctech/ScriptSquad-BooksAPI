using BooksApi.Data;
using BooksApi.Middleware;
using BooksApi.Repositories;
using BooksApi.Services;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Settings come from environment variables, so the same build runs anywhere.
if (builder.Configuration["PORT"] is { Length: > 0 } port)
{
    builder.WebHost.UseUrls($"http://+:{port}");
}

builder.Services.AddDbContext<BooksDbContext>((services, options) =>
{
    var path = services.GetRequiredService<IConfiguration>()["DB_PATH"];
    var connection = new SqliteConnectionStringBuilder { DataSource = string.IsNullOrEmpty(path) ? "books.db" : path };
    options.UseSqlite(connection.ToString());
});

builder.Services.AddScoped<IBookRepository, BookRepository>();
builder.Services.AddScoped<IBookService, BookService>();

// Without this, a badly typed JSON value returns internal .NET type names to the caller.
builder.Services.AddControllers()
    .AddJsonOptions(options => options.AllowInputFormatterExceptionMessages = false);

builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

var app = builder.Build();

// Create or update the database tables before accepting requests.
using (var scope = app.Services.CreateScope())
{
    await scope.ServiceProvider.GetRequiredService<BooksDbContext>().Database.MigrateAsync();
}

app.UseExceptionHandler();
app.UseStatusCodePages(); // Gives errors with no body, such as an unknown URL, the same format.

app.MapControllers();

app.MapGet("/health", async (BooksDbContext db, CancellationToken cancellationToken) =>
    await db.Database.CanConnectAsync(cancellationToken)
        ? Results.Ok(new { status = "healthy" })
        : Results.Problem(statusCode: StatusCodes.Status503ServiceUnavailable, detail: "The database is unreachable."));

app.Run();
