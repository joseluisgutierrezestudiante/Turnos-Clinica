using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TurnosClinica.Domain.Entities;
using TurnosClinica.Domain.Enums;
using TurnosClinica.Infrastructure.Data;

namespace TurnosClinica.Tests.Api;

public class IntegrationApiTests : IClassFixture<ApiFactory>
{
    private readonly ApiFactory _factory;

    public IntegrationApiTests(ApiFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Auth_Login_Me_Refresh_Rotativo_Logout()
    {
        await _factory.ResetDbAsync(async db =>
        {
            db.Usuarios.Add(new User
            {
                Email = "paciente@test.com",
                PasswordHash = BCrypt.Net.BCrypt.HashPassword("Paciente123*"),
                Rol = Rol.PACIENTE,
                Nombre = "Paciente Test",
                Activo = true,
                Paciente = new Paciente { Nombre = "Paciente", Apellidos = "Test", NumeroHistoria = "HC-000001", Email = "paciente@test.com", Activo = true }
            });
            await Task.CompletedTask;
        });

        var client = _factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost"), HandleCookies = false });

        var login = await client.PostAsJsonAsync("/api/auth/login", new { email = "paciente@test.com", password = "Paciente123*" });
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        var loginBody = await login.Content.ReadFromJsonAsync<AuthPayload>();
        Assert.NotNull(loginBody);
        Assert.False(string.IsNullOrWhiteSpace(loginBody!.AccessToken));
        var oldRefresh = GetCookieValue(login, "refresh_token");
        Assert.False(string.IsNullOrWhiteSpace(oldRefresh));

        using (var meReq = new HttpRequestMessage(HttpMethod.Get, "/api/auth/me"))
        {
            meReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", loginBody.AccessToken);
            var me = await client.SendAsync(meReq);
            Assert.Equal(HttpStatusCode.OK, me.StatusCode);
        }

        using var refreshReq = new HttpRequestMessage(HttpMethod.Post, "/api/auth/refresh");
        refreshReq.Headers.Add("Cookie", $"refresh_token={oldRefresh}");
        var refresh = await client.SendAsync(refreshReq);
        var refreshText = await refresh.Content.ReadAsStringAsync();
        Assert.True(refresh.StatusCode == HttpStatusCode.OK, refreshText);
        var refreshBody = await refresh.Content.ReadFromJsonAsync<AuthPayload>();
        Assert.NotNull(refreshBody);
        var newRefresh = GetCookieValue(refresh, "refresh_token");
        Assert.False(string.IsNullOrWhiteSpace(newRefresh));
        Assert.NotEqual(oldRefresh, newRefresh);

        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ClinicaDbContext>();
            var tokens = await db.RefreshTokens.OrderBy(t => t.Id).ToListAsync();
            Assert.Equal(2, tokens.Count);
            Assert.NotNull(tokens[0].RevocadoEn);
            Assert.False(string.IsNullOrWhiteSpace(tokens[0].ReemplazadoPorHash));
            Assert.Null(tokens[1].RevocadoEn);
        }

        // Reusar token viejo => 401 y revoca activos
        using (var staleReq = new HttpRequestMessage(HttpMethod.Post, "/api/auth/refresh"))
        {
            staleReq.Headers.Add("Cookie", $"refresh_token={oldRefresh}");
            var reuse = await client.SendAsync(staleReq);
            Assert.Equal(HttpStatusCode.Unauthorized, reuse.StatusCode);
        }

        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ClinicaDbContext>();
            Assert.Equal(0, await db.RefreshTokens.CountAsync(t => t.RevocadoEn == null));
        }

        using (var logoutReq = new HttpRequestMessage(HttpMethod.Post, "/api/auth/logout"))
        {
            logoutReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", refreshBody!.AccessToken);
            logoutReq.Headers.Add("Cookie", $"refresh_token={newRefresh}");
            var logout = await client.SendAsync(logoutReq);
            Assert.Equal(HttpStatusCode.NoContent, logout.StatusCode);
        }

        using (var afterReq = new HttpRequestMessage(HttpMethod.Post, "/api/auth/refresh"))
        {
            afterReq.Headers.Add("Cookie", $"refresh_token={newRefresh}");
            var refreshAfterLogout = await client.SendAsync(afterReq);
            Assert.Equal(HttpStatusCode.Unauthorized, refreshAfterLogout.StatusCode);
        }
    }

    [Fact]
    public async Task Paciente_No_Puede_Confirmar_Turno_Ni_Crear_Doctor()
    {
        int turnoId = 0;
        await _factory.ResetDbAsync(async db =>
        {
            var servicio = new Servicio { Nombre = "Consulta", DuracionMin = 30, Precio = 1000, Activo = true };
            var esp = new Especialidad { Nombre = "Clinica" };
            var doctorUser = new User { Email = "doc@test.com", PasswordHash = "x", Rol = Rol.DOCTOR, Nombre = "Doctor Uno", Activo = true };
            var doctor = new Doctor { Matricula = "MAT-1", User = doctorUser, Especialidad = esp, Activo = true };
            var pacienteUser = new User { Email = "paciente2@test.com", PasswordHash = BCrypt.Net.BCrypt.HashPassword("Paciente123*"), Rol = Rol.PACIENTE, Nombre = "Paciente Dos", Activo = true, Paciente = new Paciente { Nombre = "Paciente", Apellidos = "Dos", NumeroHistoria = "HC-000002", Email = "paciente2@test.com", Activo = true } };
            db.Servicios.Add(servicio); db.Doctores.Add(doctor); db.Usuarios.Add(pacienteUser);
            await db.SaveChangesAsync();
            db.Turnos.Add(new Turno { Codigo = "T-2026-00001", PacienteId = pacienteUser.Paciente!.Id, DoctorId = doctor.Id, ServicioId = servicio.Id, FechaInicio = new DateTime(2026, 12, 22, 10, 0, 0), FechaFin = new DateTime(2026, 12, 22, 10, 30, 0), Estado = EstadoTurno.PENDIENTE, CreadoPorId = pacienteUser.Id });
            await db.SaveChangesAsync();
            turnoId = db.Turnos.Single().Id;
        });

        var client = _factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });
        var login = await client.PostAsJsonAsync("/api/auth/login", new { email = "paciente2@test.com", password = "Paciente123*" });
        var body = await login.Content.ReadFromJsonAsync<AuthPayload>();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", body!.AccessToken);

        Assert.Equal(HttpStatusCode.Forbidden, (await client.PatchAsync($"/api/turnos/{turnoId}/confirmar", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.PostAsJsonAsync("/api/doctores", new { nombre = "X", apellido = "Y", matricula = "M-9", email = "x@y.com", password = "Password1*" })).StatusCode);
    }

    [Fact]
    public async Task Reservar_Mismo_Slot_Dos_Veces_Devuelve_409_ProblemDetails()
    {
        int doctorId = 0; int servicioId = 0; int pacienteId = 0;
        var inicio = DateTime.Today.AddDays(1).AddHours(10);
        await _factory.ResetDbAsync(async db =>
        {
            var esp = new Especialidad { Nombre = "Clinica" };
            var servicio = new Servicio { Nombre = "Consulta", DuracionMin = 30, Precio = 1000, Activo = true };
            var doctorUser = new User { Email = "doc2@test.com", PasswordHash = "x", Rol = Rol.DOCTOR, Nombre = "Doctor Dos", Activo = true };
            var doctor = new Doctor { Matricula = "MAT-2", User = doctorUser, Especialidad = esp, Activo = true };
            db.Doctores.Add(doctor); db.Servicios.Add(servicio);
            var dia = (DiaSemana)(((int)inicio.DayOfWeek + 6) % 7);
            db.Horarios.Add(new Horario { Doctor = doctor, DiaSemana = dia, HoraInicio = new TimeSpan(8, 0, 0), HoraFin = new TimeSpan(12, 0, 0), Activo = true });
            var pacienteUser = new User { Email = "paciente3@test.com", PasswordHash = BCrypt.Net.BCrypt.HashPassword("Paciente123*"), Rol = Rol.PACIENTE, Nombre = "Paciente Tres", Activo = true, Paciente = new Paciente { Nombre = "Paciente", Apellidos = "Tres", NumeroHistoria = "HC-000003", Email = "paciente3@test.com", Activo = true } };
            db.Usuarios.Add(pacienteUser);
            await db.SaveChangesAsync();
            doctorId = doctor.Id; servicioId = servicio.Id; pacienteId = pacienteUser.Paciente!.Id;
        });

        var client = _factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });
        var login = await client.PostAsJsonAsync("/api/auth/login", new { email = "paciente3@test.com", password = "Paciente123*" });
        var body = await login.Content.ReadFromJsonAsync<AuthPayload>();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", body!.AccessToken);

        var payload = new { pacienteId, doctorId, servicioId, consultorioId = (int?)null, fechaInicio = inicio, motivoConsulta = "Control" };
        var first = await client.PostAsJsonAsync("/api/turnos", payload);
        Assert.Equal(HttpStatusCode.OK, first.StatusCode);

        var second = await client.PostAsJsonAsync("/api/turnos", payload);
        Assert.Equal(HttpStatusCode.Conflict, second.StatusCode);
        Assert.Contains("application/problem+json", second.Content.Headers.ContentType?.ToString());
        var problem = await second.Content.ReadFromJsonAsync<ProblemPayload>();
        Assert.Equal("TURNO_SOLAPADO", problem!.ErrorCode);
    }

    private static string? GetCookieValue(HttpResponseMessage response, string name)
    {
        if (!response.Headers.TryGetValues("Set-Cookie", out var values)) return null;
        foreach (var value in values)
        {
            var prefix = name + "=";
            if (!value.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) continue;
            var end = value.IndexOf(';');
            return end >= 0 ? value[prefix.Length..end] : value[prefix.Length..];
        }
        return null;
    }

    private sealed record AuthPayload(string AccessToken, UserPayload Usuario);
    private sealed record UserPayload(int Id, string Nombre, string Email, string Rol);
    private sealed record ProblemPayload(int Status, string? Title, string? Detail, string? ErrorCode);
}
