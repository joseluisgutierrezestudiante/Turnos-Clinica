using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using TurnosClinica.Api.Options;
using TurnosClinica.Domain.Entities;

namespace TurnosClinica.Api.Services;

public sealed class TokenService
{
    private readonly JwtOptions _opciones;

    public TokenService(IOptions<JwtOptions> opciones)
    {
        _opciones = opciones.Value;
    }

    public (string Token, DateTime Expira) CrearAccessToken(User usuario)
    {
        var expira = DateTime.UtcNow.AddMinutes(_opciones.AccessTokenMinutes);

        var claims = new List<Claim>
        {
            new("sub", usuario.Id.ToString()),
            new("name", usuario.Nombre),
            new("email", usuario.Email),
            new("role", usuario.Rol.ToString())
        };

        if (usuario.Doctor is not null)
        {
            claims.Add(new Claim("doctorId", usuario.Doctor.Id.ToString()));
        }

        if (usuario.Paciente is not null)
        {
            claims.Add(new Claim("pacienteId", usuario.Paciente.Id.ToString()));
        }

        var descriptor = new SecurityTokenDescriptor
        {
            Subject = new ClaimsIdentity(claims),
            Issuer = _opciones.Issuer,
            Audience = _opciones.Audience,
            NotBefore = DateTime.UtcNow,
            Expires = expira,
            SigningCredentials = new SigningCredentials(
                new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_opciones.Key)),
                SecurityAlgorithms.HmacSha256)
        };

        var token = new JsonWebTokenHandler().CreateToken(descriptor);
        return (token, expira);
    }

    public DateTime ExpiraRefreshToken() => DateTime.UtcNow.AddDays(_opciones.RefreshTokenDays);

    public static string GenerarRefreshToken() =>
        Convert.ToBase64String(RandomNumberGenerator.GetBytes(64))
            .Replace("+", "-")
            .Replace("/", "_")
            .Replace("=", string.Empty);

    public static string HashToken(string token) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
}
