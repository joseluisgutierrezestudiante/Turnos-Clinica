using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using TurnosClinica.Domain.Entities;
using TurnosClinica.Domain.Enums;
using TurnosClinica.Infrastructure.Data;

namespace TurnosClinica.Tests.Api;

public class CatalogoPacienteIntegrationTests : IClassFixture<ApiFactory>
{
    private readonly ApiFactory _factory;

    public CatalogoPacienteIntegrationTests(ApiFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Especialidades_CRUD_Completo()
    {
        await _factory.ResetDbAsync(async db =>
        {
            var admin = new User
            {
                Email = "admin@test.com",
                PasswordHash = BCrypt.Net.BCrypt.HashPassword("Admin123*"),
                Rol = Rol.ADMIN,
                Nombre = "Admin Test",
                Activo = true
            };
            db.Usuarios.Add(admin);
            await db.SaveChangesAsync();
        });

        var client = _factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });
        var token = await LoginAsync(client, "admin@test.com", "Admin123*");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        // Crear
        var crear = await client.PostAsJsonAsync("/api/especialidades", new
        {
            nombre = "Cardiología",
            descripcion = "Corazón",
            activo = true
        });
        Assert.Equal(HttpStatusCode.Created, crear.StatusCode);
        var creado = await crear.Content.ReadFromJsonAsync<EspecialidadDto>();
        Assert.NotNull(creado);
        Assert.Equal("Cardiología", creado!.Nombre);

        var id = creado.Id;

        // Listar
        var listar = await client.GetAsync("/api/especialidades");
        Assert.Equal(HttpStatusCode.OK, listar.StatusCode);
        var lista = await listar.Content.ReadFromJsonAsync<PagedDto<EspecialidadDto>>();
        Assert.NotNull(lista);
        Assert.True(lista!.Items.Any(e => e.Nombre == "Cardiología"));

        // Obtener por id
        var obtener = await client.GetAsync($"/api/especialidades/{id}");
        Assert.Equal(HttpStatusCode.OK, obtener.StatusCode);

        // Actualizar
        var actualizar = await client.PutAsJsonAsync($"/api/especialidades/{id}", new
        {
            nombre = "Cardiología Avanzada",
            descripcion = "Corazón avanzado",
            activo = true
        });
        Assert.Equal(HttpStatusCode.OK, actualizar.StatusCode);
        var actualizado = await actualizar.Content.ReadFromJsonAsync<EspecialidadDto>();
        Assert.Equal("Cardiología Avanzada", actualizado!.Nombre);

        // Eliminar
        var eliminar = await client.DeleteAsync($"/api/especialidades/{id}");
        Assert.True(eliminar.StatusCode == HttpStatusCode.NoContent || eliminar.StatusCode == HttpStatusCode.OK);
    }

    [Fact]
    public async Task Servicios_CRUD_Completo()
    {
        await _factory.ResetDbAsync(async db =>
        {
            var admin = new User
            {
                Email = "admin2@test.com",
                PasswordHash = BCrypt.Net.BCrypt.HashPassword("Admin123*"),
                Rol = Rol.ADMIN,
                Nombre = "Admin Test 2",
                Activo = true
            };
            var esp = new Especialidad { Nombre = "Clinica", Descripcion = "General", Activo = true };
            db.Usuarios.Add(admin);
            db.Especialidades.Add(esp);
            await db.SaveChangesAsync();
        });

        var client = _factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });
        var token = await LoginAsync(client, "admin2@test.com", "Admin123*");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        int espId;
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ClinicaDbContext>();
            espId = db.Especialidades.Single(e => e.Nombre == "Clinica").Id;
        }

        var crear = await client.PostAsJsonAsync("/api/servicios", new
        {
            nombre = "Consulta general",
            descripcion = "Consulta de 30 min",
            especialidadId = espId,
            duracionMin = 30,
            precio = 25m,
            activo = true
        });
        Assert.Equal(HttpStatusCode.OK, crear.StatusCode);
        var creado = await crear.Content.ReadFromJsonAsync<ServicioDto>();
        Assert.NotNull(creado);
        Assert.Equal("Consulta general", creado!.Nombre);

        var listar = await client.GetAsync("/api/servicios");
        Assert.Equal(HttpStatusCode.OK, listar.StatusCode);
    }

    [Fact]
    public async Task Pacientes_CRUD_Completo()
    {
        await _factory.ResetDbAsync(async db =>
        {
            var recepcion = new User
            {
                Email = "recepcion@test.com",
                PasswordHash = BCrypt.Net.BCrypt.HashPassword("Recepcion123*"),
                Rol = Rol.RECEPCION,
                Nombre = "Recepcion Test",
                Activo = true
            };
            db.Usuarios.Add(recepcion);
            await db.SaveChangesAsync();
        });

        var client = _factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });
        var login = await client.PostAsJsonAsync("/api/auth/login", new
        {
            email = "recepcion@test.com",
            password = "Recepcion123*"
        });
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        var body = await login.Content.ReadFromJsonAsync<AuthPayload>();
        string token = body.AccessToken;
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var crear = await client.PostAsJsonAsync("/api/pacientes", new
        {
            nombre = "Juan",
            apellidos = "Pérez",
            fechaNacimiento = "1985-05-10",
            genero = "MASCULINO",
            telefono = "555-1234",
            email = "juan.perez@mail.com",
            obraSocial = "OSDE",
            alergias = "Ninguna",
            notas = "Paciente nuevo"
        });
        Assert.Equal(HttpStatusCode.OK, crear.StatusCode);
        var creado = await crear.Content.ReadFromJsonAsync<PacienteDto>();
        Assert.NotNull(creado);
        Assert.Equal("Juan", creado!.Nombre);
        Assert.NotNull(creado.NumeroHistoria);

        var listar = await client.GetAsync("/api/pacientes");
        Assert.Equal(HttpStatusCode.OK, listar.StatusCode);
    }

    private static async Task<string> LoginAsync(HttpClient client, string email, string password)
    {
        var login = await client.PostAsJsonAsync("/api/auth/login", new { email, password });
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        var body = await login.Content.ReadFromJsonAsync<AuthPayload>();
        return body.AccessToken;
    }

    private sealed record AuthPayload(string AccessToken, UsuarioPayload Usuario);
    private sealed record UsuarioPayload(int Id, string Nombre, string Email, string Rol);
    private sealed record EspecialidadDto(int Id, string Nombre, string? Descripcion, bool Activo);
    private sealed record ServicioDto(int Id, string Nombre, string? Descripcion, int? EspecialidadId, string? Especialidad, int DuracionMin, decimal Precio, bool Activo);
    private sealed record PacienteDto(int Id, int? UserId, string NumeroHistoria, string Nombre, string? Apellidos, DateTime? FechaNacimiento, string Genero, string? Telefono, string? Email, string? ObraSocial, string? Alergias, string? Notas, bool Activo);
    private sealed record PagedDto<T>(IReadOnlyList<T> Items, int Total, int Pagina, int Tamano);
}
