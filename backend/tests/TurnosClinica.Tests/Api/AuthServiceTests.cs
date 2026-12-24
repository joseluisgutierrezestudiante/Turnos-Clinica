using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using TurnosClinica.Api.Dtos.Auth;
using TurnosClinica.Api.Options;
using TurnosClinica.Api.Services;
using TurnosClinica.Domain.Entities;
using TurnosClinica.Domain.Enums;
using TurnosClinica.Domain.Exceptions;
using TurnosClinica.Infrastructure.Data;
using TurnosClinica.Tests.Infrastructure;

namespace TurnosClinica.Tests.Api;

public class AuthServiceTests
{
    private const string Password = "Secreta123";

    [Fact]
    public async Task Login_CredencialesValidas_DevuelveTokenYPersisteRefreshHasheado()
    {
        using var bd = new SqliteDb();
        var servicio = CrearServicio(bd.Db);
        var usuario = AgregarUsuario(bd.Db);

        var (respuesta, refresh) = await servicio.LoginAsync(
            new LoginRequest("ana@test.com", Password), "127.0.0.1", CancellationToken.None);

        Assert.False(string.IsNullOrWhiteSpace(respuesta.AccessToken));
        Assert.True(respuesta.ExpiraEn > DateTime.UtcNow);
        Assert.Equal("ana@test.com", respuesta.Usuario.Email);
        Assert.Equal("ADMIN", respuesta.Usuario.Rol);
        Assert.NotNull(usuario.UltimoAcceso);

        var token = Assert.Single(bd.Db.RefreshTokens);
        Assert.Equal(TokenService.HashToken(refresh), token.TokenHash);
        Assert.NotEqual(refresh, token.TokenHash);
        Assert.Equal("127.0.0.1", token.CreadoIp);
        Assert.Single(bd.Db.Auditoria);
    }

    [Fact]
    public async Task Login_EmailConMayusculasYEspacios_SeNormaliza()
    {
        using var bd = new SqliteDb();
        var servicio = CrearServicio(bd.Db);
        AgregarUsuario(bd.Db);

        var (respuesta, _) = await servicio.LoginAsync(
            new LoginRequest("  ANA@Test.COM ", Password), null, CancellationToken.None);

        Assert.Equal("ana@test.com", respuesta.Usuario.Email);
    }

    [Fact]
    public async Task Login_PasswordIncorrecta_LanzaNoAutenticado()
    {
        using var bd = new SqliteDb();
        var servicio = CrearServicio(bd.Db);
        AgregarUsuario(bd.Db);

        await Assert.ThrowsAsync<NoAutenticadoException>(() => servicio.LoginAsync(
            new LoginRequest("ana@test.com", "incorrecta"), null, CancellationToken.None));
    }

    [Fact]
    public async Task Login_UsuarioInactivo_LanzaNoAutenticado()
    {
        using var bd = new SqliteDb();
        var servicio = CrearServicio(bd.Db);
        AgregarUsuario(bd.Db, activo: false);

        await Assert.ThrowsAsync<NoAutenticadoException>(() => servicio.LoginAsync(
            new LoginRequest("ana@test.com", Password), null, CancellationToken.None));
    }

    [Fact]
    public async Task Refresh_TokenVigente_RotaTokenYRevocaElAnterior()
    {
        using var bd = new SqliteDb();
        var servicio = CrearServicio(bd.Db);
        AgregarUsuario(bd.Db);

        var (_, refresh) = await servicio.LoginAsync(
            new LoginRequest("ana@test.com", Password), null, CancellationToken.None);

        var hashAnterior = TokenService.HashToken(refresh);

        var (respuesta, nuevo) = await servicio.RefrescarAsync(refresh, "127.0.0.1", CancellationToken.None);

        Assert.NotEqual(refresh, nuevo);
        Assert.False(string.IsNullOrWhiteSpace(respuesta.AccessToken));

        var anterior = await bd.Db.RefreshTokens
            .AsNoTracking()
            .SingleAsync(t => t.TokenHash == hashAnterior);
        Assert.NotNull(anterior.RevocadoEn);
        Assert.Equal(TokenService.HashToken(nuevo), anterior.ReemplazadoPorHash);
        Assert.Equal(2, await bd.Db.RefreshTokens.CountAsync());
    }

    [Theory]
    [InlineData(null)]
    [InlineData("token-invalido")]
    public async Task Refresh_TokenInexistente_LanzaNoAutenticado(string? token)
    {
        using var bd = new SqliteDb();
        var servicio = CrearServicio(bd.Db);

        await Assert.ThrowsAsync<NoAutenticadoException>(
            () => servicio.RefrescarAsync(token, null, CancellationToken.None));
    }

    [Fact]
    public async Task Refresh_TokenExpirado_LanzaNoAutenticado()
    {
        using var bd = new SqliteDb();
        var servicio = CrearServicio(bd.Db);
        var usuario = AgregarUsuario(bd.Db);
        var token = TokenService.GenerarRefreshToken();

        bd.Db.RefreshTokens.Add(new RefreshToken
        {
            UserId = usuario.Id,
            TokenHash = TokenService.HashToken(token),
            ExpiraEn = DateTime.UtcNow.AddDays(-1)
        });
        await bd.Db.SaveChangesAsync();

        await Assert.ThrowsAsync<NoAutenticadoException>(
            () => servicio.RefrescarAsync(token, null, CancellationToken.None));
    }

    [Fact]
    public async Task Logout_RevocaTokenYEsIdempotente()
    {
        using var bd = new SqliteDb();
        var servicio = CrearServicio(bd.Db);
        AgregarUsuario(bd.Db);

        var (_, refresh) = await servicio.LoginAsync(
            new LoginRequest("ana@test.com", Password), null, CancellationToken.None);

        await servicio.CerrarSesionAsync(refresh, CancellationToken.None);

        var token = await bd.Db.RefreshTokens.SingleAsync();
        Assert.NotNull(token.RevocadoEn);

        await servicio.CerrarSesionAsync(refresh, CancellationToken.None);
        await servicio.CerrarSesionAsync(null, CancellationToken.None);
    }

    [Fact]
    public async Task Registro_CreaUsuarioYPacienteConNumeroHistoriaSecuencial()
    {
        using var bd = new SqliteDb();
        var servicio = CrearServicio(bd.Db);

        var (respuesta, _) = await servicio.RegistrarPacienteAsync(
            new RegistroPacienteRequest("Ana", "Pérez", "ana@test.com", Password, "555", null, "OSDE"),
            null,
            CancellationToken.None);

        var paciente = await bd.Db.Pacientes.Include(p => p.User).SingleAsync();
        Assert.Equal("HC-000001", paciente.NumeroHistoria);
        Assert.Equal(Rol.PACIENTE, paciente.User!.Rol);
        Assert.Equal("ana@test.com", paciente.User.Email);
        Assert.Equal("PACIENTE", respuesta.Usuario.Rol);
        Assert.Single(bd.Db.RefreshTokens);

        await servicio.RegistrarPacienteAsync(
            new RegistroPacienteRequest("Juan", "Gómez", "juan@test.com", Password, null, null, null),
            null,
            CancellationToken.None);

        var segundo = await bd.Db.Pacientes.SingleAsync(p => p.Email == "juan@test.com");
        Assert.Equal("HC-000002", segundo.NumeroHistoria);
    }

    [Fact]
    public async Task Refresh_ReutilizarTokenRevocado_RevocaTodaLaFamilia()
    {
        using var bd = new SqliteDb();
        var servicio = CrearServicio(bd.Db);
        AgregarUsuario(bd.Db);

        var (_, primero) = await servicio.LoginAsync(
            new LoginRequest("ana@test.com", Password), null, CancellationToken.None);
        var (_, segundo) = await servicio.RefrescarAsync(primero, null, CancellationToken.None);

        await Assert.ThrowsAsync<NoAutenticadoException>(
            () => servicio.RefrescarAsync(primero, null, CancellationToken.None));

        Assert.Equal(0, await bd.Db.RefreshTokens.CountAsync(t => t.RevocadoEn == null));

        await Assert.ThrowsAsync<NoAutenticadoException>(
            () => servicio.RefrescarAsync(segundo, null, CancellationToken.None));
    }

    [Fact]
    public async Task Registro_NumeroHistoriaTomaElMayorExistente()
    {
        using var bd = new SqliteDb();
        var servicio = CrearServicio(bd.Db);

        bd.Db.Pacientes.Add(new Paciente { NumeroHistoria = "HC-000005", Nombre = "Existente" });
        await bd.Db.SaveChangesAsync();

        await servicio.RegistrarPacienteAsync(
            new RegistroPacienteRequest("Ana", "Pérez", "ana@test.com", Password, null, null, null),
            null,
            CancellationToken.None);

        var nuevo = await bd.Db.Pacientes.SingleAsync(p => p.Email == "ana@test.com");
        Assert.Equal("HC-000006", nuevo.NumeroHistoria);
    }

    [Fact]
    public async Task Registro_EmailDuplicado_LanzaConflicto()
    {
        using var bd = new SqliteDb();
        var servicio = CrearServicio(bd.Db);
        AgregarUsuario(bd.Db);

        var ex = await Assert.ThrowsAsync<ConflictoException>(() => servicio.RegistrarPacienteAsync(
            new RegistroPacienteRequest("Ana", "Pérez", "ana@test.com", Password, null, null, null),
            null,
            CancellationToken.None));

        Assert.Equal("EMAIL_DUPLICADO", ex.Codigo);
    }

    private static AuthService CrearServicio(ClinicaDbContext db) =>
        new(db, new TokenService(Options.Create(new JwtOptions
        {
            Issuer = "TurnosClinicaTests",
            Audience = "TurnosClinicaTests",
            Key = new string('k', 64),
            AccessTokenMinutes = 60,
            RefreshTokenDays = 7
        })), new LoginAttemptStore());

    private static User AgregarUsuario(
        ClinicaDbContext db,
        string email = "ana@test.com",
        bool activo = true)
    {
        var usuario = new User
        {
            Nombre = "Ana",
            Email = email,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(Password, workFactor: 4),
            Rol = Rol.ADMIN,
            Activo = activo
        };

        db.Usuarios.Add(usuario);
        db.SaveChanges();

        return usuario;
    }
}
