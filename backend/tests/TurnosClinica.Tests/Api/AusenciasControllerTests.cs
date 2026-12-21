using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TurnosClinica.Api.Controllers;
using TurnosClinica.Api.Dtos.Ausencias;
using TurnosClinica.Api.Validators;
using TurnosClinica.Domain.Entities;
using TurnosClinica.Domain.Enums;
using TurnosClinica.Domain.Exceptions;
using TurnosClinica.Infrastructure.Data;
using TurnosClinica.Tests.Infrastructure;
using System.Security.Claims;
using Microsoft.AspNetCore.Http;

namespace TurnosClinica.Tests.Api;

public class AusenciasControllerTests
{
    [Fact]
    public async Task Aprobar_ConTurnosActivosEnRango_DevuelveConflictConTurnosAfectados()
    {
        using var bd = new SqliteDb();
        var db = bd.Db;
        var hoy = DateTime.Today.AddDays(2);

        var admin = new User { Nombre = "Admin", Email = "admin@test.com", PasswordHash = "hash", Rol = Rol.ADMIN, Activo = true };
        var doctor = new Doctor
        {
            User = new User { Nombre = "Dra. Laura Méndez", Email = "laura@test.com", PasswordHash = "hash", Rol = Rol.DOCTOR, Activo = true },
            Activo = true
        };
        var paciente = new Paciente { Nombre = "Ana", Apellidos = "Pérez", NumeroHistoria = "HC-000001", Activo = true };
        var servicio = new Servicio { Nombre = "Consulta", DuracionMin = 30, Precio = 1000m, Activo = true };
        db.Usuarios.Add(admin);
        db.Doctores.Add(doctor);
        db.Pacientes.Add(paciente);
        db.Servicios.Add(servicio);
        await db.SaveChangesAsync();

        db.Turnos.Add(new Turno
        {
            Codigo = "T-TEST-00001",
            PacienteId = paciente.Id,
            DoctorId = doctor.Id,
            ServicioId = servicio.Id,
            FechaInicio = hoy.AddHours(10),
            FechaFin = hoy.AddHours(10).AddMinutes(30),
            Estado = EstadoTurno.PENDIENTE
        });
        db.Ausencias.Add(new Ausencia
        {
            DoctorId = doctor.Id,
            Desde = hoy.AddHours(9),
            Hasta = hoy.AddHours(12),
            Tipo = TipoAusencia.VACACIONES,
            Estado = EstadoAusencia.PENDIENTE
        });
        await db.SaveChangesAsync();

        var ausenciaId = db.Ausencias.Single().Id;
        var controller = new AusenciasController(db, new AusenciaRequestValidator());
        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext
            {
                User = new ClaimsPrincipal(new ClaimsIdentity(
                [
                    new Claim("sub", admin.Id.ToString()),
                    new Claim("role", "ADMIN"),
                    new Claim(ClaimTypes.NameIdentifier, admin.Id.ToString()),
                    new Claim(ClaimTypes.Role, "ADMIN")
                ], "test"))
            }
        };

        var resultado = await controller.Aprobar(ausenciaId, CancellationToken.None);

        var conflict = Assert.IsType<ConflictObjectResult>(resultado.Result);
        var problem = Assert.IsType<ProblemDetails>(conflict.Value);
        Assert.Equal(409, problem.Status);
        Assert.Equal("TURNOS_AFECTADOS", problem.Extensions["errorCode"]);
        Assert.NotNull(problem.Extensions["turnosAfectados"]);
    }

    [Fact]
    public async Task Aprobar_SinTurnosActivos_ApruebaAusencia()
    {
        using var bd = new SqliteDb();
        var db = bd.Db;
        var hoy = DateTime.Today.AddDays(2);

        var admin = new User { Nombre = "Admin", Email = "admin2@test.com", PasswordHash = "hash", Rol = Rol.ADMIN, Activo = true };
        var doctor = new Doctor
        {
            User = new User { Nombre = "Dr. Test", Email = "dr@test.com", PasswordHash = "hash", Rol = Rol.DOCTOR, Activo = true },
            Activo = true
        };
        db.Usuarios.Add(admin);
        db.Doctores.Add(doctor);
        await db.SaveChangesAsync();

        db.Ausencias.Add(new Ausencia
        {
            DoctorId = doctor.Id,
            Desde = hoy.AddHours(9),
            Hasta = hoy.AddHours(12),
            Tipo = TipoAusencia.ENFERMEDAD,
            Estado = EstadoAusencia.PENDIENTE
        });
        await db.SaveChangesAsync();
        var ausenciaId = db.Ausencias.Single().Id;

        var controller = new AusenciasController(db, new AusenciaRequestValidator());
        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext
            {
                User = new ClaimsPrincipal(new ClaimsIdentity(
                [
                    new Claim("sub", admin.Id.ToString()),
                    new Claim("role", "ADMIN"),
                    new Claim(ClaimTypes.NameIdentifier, admin.Id.ToString()),
                    new Claim(ClaimTypes.Role, "ADMIN")
                ], "test"))
            }
        };

        var resultado = await controller.Aprobar(ausenciaId, CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(resultado.Result);
        var dto = Assert.IsType<AusenciaDto>(ok.Value);
        Assert.Equal(EstadoAusencia.APROBADA, dto.Estado);
    }
}

