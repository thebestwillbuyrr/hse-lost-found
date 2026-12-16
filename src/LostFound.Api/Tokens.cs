using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace LostFound.Api;

// Выпуск JWT. Ключ подписи берётся из настройки Jwt:Key (переменная окружения Jwt__Key).
// Если ключ не задан, создаётся случайный ключ на время работы процесса:
// в репозитории ключа нет, а токены перестают действовать после перезапуска.
public class Tokens
{
    public const string Issuer = "lost-found";
    public const string Audience = "lost-found-api";
    public static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(30);

    public SymmetricSecurityKey Key { get; }

    public Tokens(IConfiguration configuration, ILogger<Tokens> logger)
    {
        var configured = configuration["Jwt:Key"];
        if (string.IsNullOrEmpty(configured))
        {
            logger.LogWarning("Jwt:Key не задан, используется случайный ключ до перезапуска");
            Key = new SymmetricSecurityKey(RandomNumberGenerator.GetBytes(32));
        }
        else
        {
            var bytes = Encoding.UTF8.GetBytes(configured);
            if (bytes.Length < 32)
                throw new InvalidOperationException("Jwt:Key должен быть не короче 32 байт");
            Key = new SymmetricSecurityKey(bytes);
        }
    }

    public string Create(Account account)
    {
        var descriptor = new SecurityTokenDescriptor
        {
            Issuer = Issuer,
            Audience = Audience,
            Expires = DateTime.UtcNow.Add(Lifetime),
            Subject = new ClaimsIdentity(new[]
            {
                new Claim("sub", account.Login),
                new Claim("role", account.Role.ToString())
            }),
            SigningCredentials = new SigningCredentials(Key, SecurityAlgorithms.HmacSha256)
        };
        return new JsonWebTokenHandler().CreateToken(descriptor);
    }

    public TokenValidationParameters ValidationParameters() => new()
    {
        ValidIssuer = Issuer,
        ValidAudience = Audience,
        IssuerSigningKey = Key,
        ValidAlgorithms = new[] { SecurityAlgorithms.HmacSha256 },
        NameClaimType = "sub",
        RoleClaimType = "role",
        ClockSkew = TimeSpan.FromSeconds(30)
    };
}
