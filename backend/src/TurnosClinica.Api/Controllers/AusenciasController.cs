using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TurnosClinica.Api.Authorization;
using TurnosClinica.Api.Dtos.Ausencias;
using TurnosClinica.Api.Extensions;
using TurnosClinica.Domain.Entities;
using TurnosClinica.Domain.Enums;
using TurnosClinica.Domain.Exceptions;
using TurnosClinica.Infrastructure.Data;

namespace TurnosClinica.Api.Controllers;

[ApiController]
[Route("api/ausencias")]
[Authorize(Policy = Politicas.Agenda)]
public sealed class AusenciasController : ControllerBase
{
    private readonly ClinicaDbContext _db;
    private readonly IValidator<AusenciaRequest> _validador;

    public AusenciasController(ClinicaDbContext db, IValidator<AusenciaRequest> validador)
    {
        _db = db;
        _validador = validador;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<AusenciaDto>>> Listar(
        [FromQuery] EstadoAusencia? estado,
        [FromQuery] DateTime? desde,
        [FromQuery] DateTime? hasta,
        CancellationToken ct)
    {
        var query = _db.Ausencias.AsNoTracking();

        if (User.Rol() == Rol.DOCTOR)
        {
            var propio = User.DoctorId() ?? 0;
            query = query.Where(a => a.DoctorId == propio);
        }

        if (estado is not null)
        {
            query = query.Where(a => a.Estado == estado);
        }

        if (desde is not null)
        {
            query = query.Where(a => a.Hasta >= desde);
        }

        if (hasta is not null)
        {
            query = query.Where(a => a.Desde <= hasta);
        }

        return Ok(await query
            .OrderByDescending(a => a.Desde)
            .Select(a => new AusenciaDto(
                a.Id,
                a.DoctorId,
                a.Doctor.User.Nombre,
                a.Desde,
                a.Hasta,
                a.Tipo,
                a.Motivo,
                a.Estado,
                a.AprobadaPorId,
                a.AprobadaPor != null ? a.AprobadaPor.Nombre : null,
                a.CreatedAt))
            .ToListAsync(ct));
    }

    [HttpPost]
    public async Task<ActionResult<AusenciaDto>> Solicitar(AusenciaRequest peticion, CancellationToken ct)
    {
        var validacion = await _validador.ValidateAsync(peticion, ct);

        if (!validacion.IsValid)
        {
            foreach (var error in validacion.Errors)
            {
                ModelState.AddModelError(error.PropertyName, error.ErrorMessage);
            }

            return ValidationProblem(ModelState);
        }

        int doctorId;

        if (User.Rol() == Rol.DOCTOR)
        {
            doctorId = User.DoctorId()
                ?? throw new NoAutorizadoException("El usuario no tiene ficha de doctor.");
        }
        else
        {
            doctorId = peticion.DoctorId
                ?? throw new ValidacionException("Debe indicar el doctor.", "DOCTOR_REQUERIDO");
        }

        if (!await _db.Doctores.AnyAsync(d => d.Id == doctorId && d.Activo, ct))
        {
            throw new NoEncontradoException("Doctor", doctorId);
        }

        var entidad = new Ausencia
        {
            DoctorId = doctorId,
            Desde = peticion.Desde,
            Hasta = peticion.Hasta,
            Tipo = peticion.Tipo,
            Motivo = peticion.Motivo?.Trim(),
            Estado = EstadoAusencia.PENDIENTE
        };

        _db.Ausencias.Add(entidad);
        await _db.SaveChangesAsync(ct);

        return Ok(await ObtenerDtoAsync(entidad.Id, ct));
    }

    [HttpPatch("{id:int}/aprobar")]
    [Authorize(Policy = Politicas.Admin)]
    public async Task<ActionResult<AusenciaDto>> Aprobar(int id, CancellationToken ct)
    {
        var entidad = await _db.Ausencias.FindAsync([id], ct)
                      ?? throw new NoEncontradoException("Ausencia", id);

        if (entidad.Estado != EstadoAusencia.PENDIENTE)
        {
            throw new ConflictoException("La ausencia ya fue resuelta.", "AUSENCIA_RESUELTA");
        }

        var turnosAfectados = await _db.Turnos
            .AsNoTracking()
            .Where(t => t.DoctorId == entidad.DoctorId
                        && t.FechaInicio < entidad.Hasta
                        && t.FechaFin > entidad.Desde
                        && (t.Estado == EstadoTurno.PENDIENTE || t.Estado == EstadoTurno.CONFIRMADA))
            .OrderBy(t => t.FechaInicio)
            .Select(t => new
            {
                t.Id,
                t.Codigo,
                Paciente = t.Paciente.Nombre + ((t.Paciente.Apellidos ?? "") == "" ? "" : " " + t.Paciente.Apellidos),
                t.FechaInicio,
                t.FechaFin,
                Estado = t.Estado.ToString()
            })
            .ToListAsync(ct);

        if (turnosAfectados.Count > 0)
        {
            return Conflict(new ProblemDetails
            {
                Type = "https://httpstatuses.com/409",
                Status = StatusCodes.Status409Conflict,
                Title = "Conflicto",
                Detail = $"Hay {turnosAfectados.Count} turno(s) activo(s) en ese rango. Cancele o reprograme antes de aprobar la ausencia.",
                Extensions =
                {
                    ["errorCode"] = "TURNOS_AFECTADOS",
                    ["turnosAfectados"] = turnosAfectados
                }
            });
        }

        entidad.Estado = EstadoAusencia.APROBADA;
        entidad.AprobadaPorId = User.UsuarioId();

        await _db.SaveChangesAsync(ct);

        return Ok(await ObtenerDtoAsync(id, ct));
    }

    [HttpPatch("{id:int}/rechazar")]
    [Authorize(Policy = Politicas.Admin)]
    public async Task<ActionResult<AusenciaDto>> Rechazar(int id, CancellationToken ct)
    {
        var entidad = await _db.Ausencias.FindAsync([id], ct)
                      ?? throw new NoEncontradoException("Ausencia", id);

        if (entidad.Estado != EstadoAusencia.PENDIENTE)
        {
            throw new ConflictoException("La ausencia ya fue resuelta.", "AUSENCIA_RESUELTA");
        }

        entidad.Estado = EstadoAusencia.RECHAZADA;
        entidad.AprobadaPorId = User.UsuarioId();

        await _db.SaveChangesAsync(ct);

        return Ok(await ObtenerDtoAsync(id, ct));
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Eliminar(int id, CancellationToken ct)
    {
        var entidad = await _db.Ausencias.FindAsync([id], ct)
                      ?? throw new NoEncontradoException("Ausencia", id);

        if (User.Rol() == Rol.DOCTOR)
        {
            if (entidad.DoctorId != User.DoctorId())
            {
                throw new NoAutorizadoException();
            }

            if (entidad.Estado != EstadoAusencia.PENDIENTE)
            {
                throw new ConflictoException("Solo puede eliminar solicitudes pendientes.", "AUSENCIA_RESUELTA");
            }
        }

        _db.Ausencias.Remove(entidad);
        await _db.SaveChangesAsync(ct);

        return NoContent();
    }

    private Task<AusenciaDto> ObtenerDtoAsync(int id, CancellationToken ct) =>
        _db.Ausencias
            .AsNoTracking()
            .Where(a => a.Id == id)
            .Select(a => new AusenciaDto(
                a.Id,
                a.DoctorId,
                a.Doctor.User.Nombre,
                a.Desde,
                a.Hasta,
                a.Tipo,
                a.Motivo,
                a.Estado,
                a.AprobadaPorId,
                a.AprobadaPor != null ? a.AprobadaPor.Nombre : null,
                a.CreatedAt))
            .FirstAsync(ct);
}
