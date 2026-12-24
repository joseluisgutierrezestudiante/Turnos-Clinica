using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;
using TurnosClinica.Api.Dtos.Auth;
using TurnosClinica.Api.Extensions;
using TurnosClinica.Api.Options;
using TurnosClinica.Api.Services;

namespace TurnosClinica.Api.Controllers;

[ApiController]
[Route("api/auth")]
public sealed class AuthController : ControllerBase
{
    private const string CookieRefresh = "refresh_token";

    private readonly AuthService _auth;
    private readonly JwtOptions _jwt;
    private readonly IHostEnvironment _entorno;

    public AuthController(AuthService auth, IOptions<JwtOptions> jwt, IHostEnvironment entorno)
    {
        _auth = auth;
        _jwt = jwt.Value;
        _entorno = entorno;
    }

    [HttpPost("login")]
    [AllowAnonymous]
    [EnableRateLimiting("login")]
    public async Task<ActionResult<AuthResponse>> Login(LoginRequest peticion, CancellationToken ct)
    {
        var (respuesta, refresh) = await _auth.LoginAsync(peticion, Ip(), ct);
        EscribirCookie(refresh);
        return Ok(respuesta);
    }

    [HttpPost("registro")]
    [AllowAnonymous]
    [EnableRateLimiting("login")]
    public async Task<ActionResult<AuthResponse>> Registro(RegistroPacienteRequest peticion, CancellationToken ct)
    {
        var (respuesta, refresh) = await _auth.RegistrarPacienteAsync(peticion, Ip(), ct);
        EscribirCookie(refresh);
        return Ok(respuesta);
    }

    [HttpPost("refresh")]
    [AllowAnonymous]
    [EnableRateLimiting("login")]
    public async Task<ActionResult<AuthResponse>> Refresh(CancellationToken ct)
    {
        var (respuesta, refresh) = await _auth.RefrescarAsync(Request.Cookies[CookieRefresh], Ip(), ct);
        EscribirCookie(refresh);
        return Ok(respuesta);
    }

    [HttpPost("logout")]
    [AllowAnonymous]
    public async Task<IActionResult> Logout(CancellationToken ct)
    {
        await _auth.CerrarSesionAsync(Request.Cookies[CookieRefresh], ct);
        Response.Cookies.Delete(CookieRefresh, new CookieOptions { Path = "/api/auth" });
        return NoContent();
    }

    [HttpGet("me")]
    [Authorize]
    public async Task<ActionResult<UsuarioSesionDto>> Me(CancellationToken ct) =>
        Ok(await _auth.ObtenerSesionAsync(User.UsuarioId(), ct));

    private void EscribirCookie(string refresh) =>
        Response.Cookies.Append(CookieRefresh, refresh, new CookieOptions
        {
            HttpOnly = true,
            Secure = !_entorno.IsDevelopment(),
            SameSite = SameSiteMode.Lax,
            Path = "/api/auth",
            Expires = DateTimeOffset.UtcNow.AddDays(_jwt.RefreshTokenDays)
        });

    private string? Ip() => HttpContext.Connection.RemoteIpAddress?.ToString();
}
