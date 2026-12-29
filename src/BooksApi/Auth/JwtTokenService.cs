using System.Text;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace BooksApi.Auth;

/// <summary>
/// Creates signed tokens and holds the rules for checking them.
/// Nothing is stored on the server, so a token works until it expires.
/// </summary>
public class JwtTokenService
{
    public const string Issuer = "books-api";
    public const string Audience = "books-api";
    public static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(15);

    // HMAC-SHA256 needs a key of at least 256 bits.
    private const int MinimumSecretBytes = 32;

    private readonly SymmetricSecurityKey _key;
    private readonly TimeProvider _time;

    public JwtTokenService(IConfiguration configuration, TimeProvider time)
    {
        var secret = Encoding.UTF8.GetBytes(configuration["JWT_SECRET"] ?? "");
        if (secret.Length < MinimumSecretBytes)
        {
            throw new InvalidOperationException(
                $"JWT_SECRET must be set and have at least {MinimumSecretBytes} characters. See the README.");
        }

        _key = new SymmetricSecurityKey(secret);
        _time = time;

        ValidationParameters = new TokenValidationParameters
        {
            ValidIssuer = Issuer,
            ValidAudience = Audience,
            IssuerSigningKey = _key,
            ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
            ClockSkew = TimeSpan.Zero, // The default accepts tokens for 5 minutes after they expire.
            NameClaimType = JwtRegisteredClaimNames.Sub
        };
    }

    public TokenValidationParameters ValidationParameters { get; }

    public string CreateToken(string username)
    {
        var now = _time.GetUtcNow().UtcDateTime;

        return new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = Issuer,
            Audience = Audience,
            Claims = new Dictionary<string, object> { [JwtRegisteredClaimNames.Sub] = username },
            IssuedAt = now,
            NotBefore = now,
            Expires = now + Lifetime,
            SigningCredentials = new SigningCredentials(_key, SecurityAlgorithms.HmacSha256)
        });
    }
}
