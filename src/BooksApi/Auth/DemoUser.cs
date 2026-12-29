using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Identity;

namespace BooksApi.Auth;

/// <summary>The one user who can log in. Only a hash of the password is known, never the password.</summary>
public class DemoUser
{
    private static readonly PasswordHasher<string> Hasher = new();

    private readonly string _passwordHash;

    public DemoUser(IConfiguration configuration)
    {
        Username = Required(configuration, "DEMO_USERNAME");
        _passwordHash = Required(configuration, "DEMO_PASSWORD_HASH");

        // Catches a hash that was pasted wrongly at startup instead of at the first login.
        // A hash made by HashPassword is always 61 bytes and starts with the format number 1.
        var bytes = new byte[_passwordHash.Length];
        if (!Convert.TryFromBase64String(_passwordHash, bytes, out var length) || length != 61 || bytes[0] != 1)
        {
            throw new InvalidOperationException("DEMO_PASSWORD_HASH is not a valid hash. See the README.");
        }
    }

    public string Username { get; }

    public static string HashPassword(string password) => Hasher.HashPassword("", password);

    public bool Matches(string username, string password)
    {
        // Both checks always run, so the response time does not reveal which one failed.
        var usernameMatches = CryptographicOperations.FixedTimeEquals(
            Encoding.UTF8.GetBytes(username), Encoding.UTF8.GetBytes(Username));
        var passwordMatches =
            Hasher.VerifyHashedPassword("", _passwordHash, password) != PasswordVerificationResult.Failed;

        return usernameMatches && passwordMatches;
    }

    private static string Required(IConfiguration configuration, string name) =>
        configuration[name] is { Length: > 0 } value
            ? value
            : throw new InvalidOperationException($"{name} is not set. See the README.");
}
