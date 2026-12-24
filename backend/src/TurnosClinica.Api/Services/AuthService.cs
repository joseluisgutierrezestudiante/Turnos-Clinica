using Microsoft.EntityFrameworkCore;
using TurnosClinica.Api.Dtos.Auth;
using TurnosClinica.Domain.Entities;
using TurnosClinica.Domain.Enums;
using TurnosClinica.Domain.Exceptions;
using TurnosClinica.Infrastructure.Data;

namespace TurnosClinica.Api.Services;

public sealed class AuthService
{
    private const int MaximoFallos = 5;
    private static readonly TimeSpan Bloqueo = TimeSpan.FromMinutes(15);

    private readonly ClinicaDbContext _db;
    private readonly TokenService _tokens;
    private readonly LoginAttemptStore _intentos;

    public AuthService(ClinicaDbContext db, TokenService tokens, LoginAttemptStore intentos)
    {
        _db = db;
        _tokens = tokens;
        _intentos = intentos;
    }

    public async Task<(AuthResponse Respuesta, string RefreshToken)> LoginAsync(
        LoginRequest peticion,
        string? ip,
        CancellationToken ct)
    {
        var email = peticion.Email.Trim().ToLowerInvariant();
        var ahora = DateTime.UtcNow;

        if (_intentos.EstaBloqueado(email, ahora, out var restante))
        {
            throw new NoAutenticadoException(
                $"Demasiados intentos fallidos. Cuenta bloqueada por {(int)restante.TotalMinutes} minutos.");
        }

        var usuario = await _db.Usuarios
            .Include(u => u.Doctor)
            .Include(u => u.Paciente)
            .FirstOrDefaultAsync(u => u.Email == email, ct);

        if (usuario is null || !usuario.Activo)
        {
            _intentos.RegistrarFallo(email, ahora, MaximoFallos, Bloqueo);
            throw new NoAutenticadoException("Email o contraseña incorrectos.");
        }

        if (!BCrypt.Net.BCrypt.Verify(peticion.Password, usuario.PasswordHash))
        {
            _intentos.RegistrarFallo(email, ahora, MaximoFallos, Bloqueo);
            throw new NoAutenticadoException("Email o contraseña incorrectos.");
        }

        _intentos.Reiniciar(email);

        usuario.UltimoAcceso = ahora;

        var refresh = EmitirRefreshToken(usuario, ip);

        _db.Auditoria.Add(new AuditLog
        {
            UserId = usuario.Id,
            Accion = "LOGIN",
            Entidad = nameof(User),
            EntidadId = usuario.Id.ToString()
        });

        await _db.SaveChangesAsync(ct);

        return (ConstruirRespuesta(usuario), refresh);
    }

    public async Task<(AuthResponse Respuesta, string RefreshToken)> RefrescarAsync(
        string? refreshToken,
        string? ip,
        CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(refreshToken))
        {
            throw new NoAutenticadoException("Sesión expirada.");
        }

        var hash = TokenService.HashToken(refreshToken);

        var actual = await _db.RefreshTokens
            .AsNoTracking()
            .Include(r => r.User).ThenInclude(u => u.Doctor)
            .Include(r => r.User).ThenInclude(u => u.Paciente)
            .FirstOrDefaultAsync(r => r.TokenHash == hash, ct);

        if (actual is null || !actual.User.Activo)
        {
            throw new NoAutenticadoException("Sesión expirada.");
        }

        var ahora = DateTime.UtcNow;

        if (actual.RevocadoEn is not null)
        {
            await RevocarTokensActivosAsync(actual.UserId, ahora, ct);
            throw new NoAutenticadoException("Sesión expirada.");
        }

        if (actual.ExpiraEn <= ahora)
        {
            throw new NoAutenticadoException("Sesión expirada.");
        }

        var nuevo = TokenService.GenerarRefreshToken();
        var nuevoHash = TokenService.HashToken(nuevo);

        await using var transaccion = await _db.Database.BeginTransactionAsync(ct);

        var rotado = await _db.RefreshTokens
            .Where(r => r.Id == actual.Id && r.RevocadoEn == null)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(r => r.RevocadoEn, ahora)
                .SetProperty(r => r.ReemplazadoPorHash, nuevoHash)
                .SetProperty(r => r.UpdatedAt, ahora), ct);

        if (rotado == 0)
        {
            await transaccion.RollbackAsync(ct);
            throw new NoAutenticadoException("Sesión expirada.");
        }

        _db.RefreshTokens.Add(new RefreshToken
        {
            UserId = actual.UserId,
            TokenHash = nuevoHash,
            ExpiraEn = _tokens.ExpiraRefreshToken(),
            CreadoIp = ip
        });

        await _db.SaveChangesAsync(ct);
        await transaccion.CommitAsync(ct);

        return (ConstruirRespuesta(actual.User), nuevo);
    }

    public async Task CerrarSesionAsync(string? refreshToken, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(refreshToken))
        {
            return;
        }

        var hash = TokenService.HashToken(refreshToken);

        var token = await _db.RefreshTokens.FirstOrDefaultAsync(r => r.TokenHash == hash, ct);

        if (token is not null && token.RevocadoEn is null)
        {
            token.RevocadoEn = DateTime.UtcNow;
            await _db.SaveChangesAsync(ct);
        }
    }

    public async Task<UsuarioSesionDto> ObtenerSesionAsync(int usuarioId, CancellationToken ct)
    {
        var usuario = await _db.Usuarios
            .Include(u => u.Doctor)
            .Include(u => u.Paciente)
            .FirstOrDefaultAsync(u => u.Id == usuarioId, ct)
            ?? throw new NoEncontradoException("Usuario", usuarioId);

        return Mapear(usuario);
    }

    public async Task<(AuthResponse Respuesta, string RefreshToken)> RegistrarPacienteAsync(
        RegistroPacienteRequest peticion,
        string? ip,
        CancellationToken ct)
    {
        var email = peticion.Email.Trim().ToLowerInvariant();

        if (await _db.Usuarios.AnyAsync(u => u.Email == email, ct))
        {
            throw new ConflictoException("El email ya está registrado.", "EMAIL_DUPLICADO");
        }

        User? usuario = null;
        string? refresh = null;

        try
        {
            await NumeroHistoria.EjecutarAsync(_db, async (numero, token) =>
            {
                usuario = new User
                {
                    Nombre = $"{peticion.Nombre.Trim()} {peticion.Apellidos.Trim()}".Trim(),
                    Email = email,
                    Telefono = peticion.Telefono,
                    PasswordHash = BCrypt.Net.BCrypt.HashPassword(peticion.Password, workFactor: 11),
                    Rol = Rol.PACIENTE,
                    Activo = true
                };

                _db.Pacientes.Add(new Paciente
                {
                    User = usuario,
                    NumeroHistoria = $"HC-{numero:D6}",
                    Nombre = peticion.Nombre.Trim(),
                    Apellidos = peticion.Apellidos.Trim(),
                    Email = email,
                    Telefono = peticion.Telefono,
                    FechaNacimiento = peticion.FechaNacimiento,
                    ObraSocial = peticion.ObraSocial
                });

                refresh = EmitirRefreshToken(usuario, ip);

                await _db.SaveChangesAsync(token);
            }, ct);
        }
        catch (DbUpdateException)
        {
            if (await _db.Usuarios.AnyAsync(u => u.Email == email, ct))
            {
                throw new ConflictoException("El email ya está registrado.", "EMAIL_DUPLICADO");
            }

            throw;
        }

        return (ConstruirRespuesta(usuario!), refresh!);
    }

    private string EmitirRefreshToken(User usuario, string? ip)
    {
        var token = TokenService.GenerarRefreshToken();

        _db.RefreshTokens.Add(new RefreshToken
        {
            UserId = usuario.Id,
            User = usuario,
            TokenHash = TokenService.HashToken(token),
            ExpiraEn = _tokens.ExpiraRefreshToken(),
            CreadoIp = ip
        });

        return token;
    }

    private Task<int> RevocarTokensActivosAsync(int userId, DateTime ahora, CancellationToken ct) =>
        _db.RefreshTokens
            .Where(r => r.UserId == userId && r.RevocadoEn == null)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(r => r.RevocadoEn, ahora)
                .SetProperty(r => r.UpdatedAt, ahora), ct);

    private AuthResponse ConstruirRespuesta(User usuario)
    {
        var (token, expira) = _tokens.CrearAccessToken(usuario);
        return new AuthResponse(token, expira, Mapear(usuario));
    }

    private static UsuarioSesionDto Mapear(User usuario) =>
        new(
            usuario.Id,
            usuario.Nombre,
            usuario.Email,
            usuario.Rol.ToString(),
            usuario.Doctor?.Id,
            usuario.Paciente?.Id);
}
