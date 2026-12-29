using BooksApi.Auth;
using BooksApi.Data;
using BooksApi.Middleware;
using BooksApi.Repositories;
using BooksApi.Services;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

// "hash-password <password>" prints a hash for DEMO_PASSWORD_HASH and exits.
if (args is ["hash-password", var password])
{
    Console.WriteLine(DemoUser.HashPassword(password));
    return;
}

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

builder.Services.AddMemoryCache();
builder.Services.AddSingleton<DemoUser>();
builder.Services.AddSingleton<ITicketStore, MemorySessionStore>();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<JwtTokenService>();

const string cookieOrToken = "CookieOrToken";

builder.Services.AddAuthentication(cookieOrToken)
    // A request with a token is judged by the token alone, even if it also has a valid cookie.
    .AddPolicyScheme(cookieOrToken, displayName: null, options => options.ForwardDefaultSelector = context =>
        context.Request.Headers.Authorization.ToString().StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase)
            ? JwtBearerDefaults.AuthenticationScheme
            : CookieAuthenticationDefaults.AuthenticationScheme)
    .AddJwtBearer(options => options.MapInboundClaims = false)
    .AddCookie(options =>
    {
        options.Cookie.Name = "books_session";
        options.Cookie.HttpOnly = true; // JavaScript cannot read it.
        options.Cookie.SameSite = SameSiteMode.Strict; // Other sites cannot use it.
        options.ExpireTimeSpan = TimeSpan.FromHours(1);
        options.SlidingExpiration = false;

        // By default this would redirect to a login page, which an API does not have.
        options.Events.OnRedirectToLogin = context =>
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            return Task.CompletedTask;
        };
        options.Events.OnRedirectToAccessDenied = context =>
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            return Task.CompletedTask;
        };
    });

// Keep sessions on the server instead of inside the cookie.
builder.Services.AddOptions<CookieAuthenticationOptions>(CookieAuthenticationDefaults.AuthenticationScheme)
    .Configure<ITicketStore>((options, store) => options.SessionStore = store);

builder.Services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
    .Configure<JwtTokenService>((options, tokens) => options.TokenValidationParameters = tokens.ValidationParameters);

builder.Services.AddAuthorization();

builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

var app = builder.Build();

// Stop now with a clear message if the login settings are missing.
app.Services.GetRequiredService<DemoUser>();
app.Services.GetRequiredService<JwtTokenService>();

// Create or update the database tables before accepting requests.
using (var scope = app.Services.CreateScope())
{
    await scope.ServiceProvider.GetRequiredService<BooksDbContext>().Database.MigrateAsync();
}

app.UseExceptionHandler();
app.UseStatusCodePages(); // Gives errors with no body, such as an unknown URL, the same format.

app.UseAuthentication(); // Who are you?
app.UseAuthorization(); // Are you allowed to do this?

app.MapControllers();

app.MapGet("/health", async (BooksDbContext db, CancellationToken cancellationToken) =>
    await db.Database.CanConnectAsync(cancellationToken)
        ? Results.Ok(new { status = "healthy" })
        : Results.Problem(statusCode: StatusCodes.Status503ServiceUnavailable, detail: "The database is unreachable."));

app.Run();
