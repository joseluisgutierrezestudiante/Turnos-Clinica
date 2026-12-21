using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TurnosClinica.Api.Authorization;
using TurnosClinica.Api.Dtos.Catalogos;
using TurnosClinica.Api.Extensions;
using TurnosClinica.Domain.Entities;
using TurnosClinica.Domain.Enums;
using TurnosClinica.Domain.Exceptions;
using TurnosClinica.Infrastructure.Data;

namespace TurnosClinica.Api.Controllers;

[ApiController]
[Route("api/horarios")]
public sealed class HorariosController : ControllerBase
{
    private readonly ClinicaDbContext _db;
    private readonly IValidator<HorarioRequest> _validador;

    public HorariosController(ClinicaDbContext db, IValidator<HorarioRequest> validador)
    {
        _db = db;
        _validador = validador;
    }

    [HttpGet]
    [Authorize(Policy = Politicas.Clinica)]
    public async Task<ActionResult<IReadOnlyList<HorarioDto>>> Listar(
        [FromQuery] int? doctorId,
        CancellationToken ct)
    {
        var consulta = _db.Horarios.AsNoTracking().AsQueryable();

        if (User.Rol() == Rol.DOCTOR)
        {
            var propio = User.DoctorId() ?? 0;
            consulta = consulta.Where(h => h.DoctorId == propio);
        }
        else if (doctorId is not null)
        {
            consulta = consulta.Where(h => h.DoctorId == doctorId);
        }

        var items = await consulta
            .OrderBy(h => h.DoctorId)
            .ThenBy(h => h.DiaSemana)
            .ThenBy(h => h.HoraInicio)
            .Select(h => new HorarioDto(
                h.Id,
                h.DoctorId,
                h.Doctor.User.Nombre,
                h.DiaSemana,
                h.HoraInicio,
                h.HoraFin,
                h.IntervaloMin,
                h.Activo))
            .ToListAsync(ct);

        return Ok(items);
    }

    [HttpPost]
    [Authorize(Policy = Politicas.Admin)]
    public async Task<ActionResult<HorarioDto>> Crear(HorarioRequest peticion, CancellationToken ct)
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

        if (!await _db.Doctores.AnyAsync(d => d.Id == peticion.DoctorId, ct))
        {
            throw new NoEncontradoException("Doctor", peticion.DoctorId);
        }

        await VerificarSolapeAsync(peticion, null, ct);

        var entidad = new Horario
        {
            DoctorId = peticion.DoctorId,
            DiaSemana = peticion.DiaSemana,
            HoraInicio = peticion.HoraInicio,
            HoraFin = peticion.HoraFin,
            IntervaloMin = peticion.IntervaloMin,
            Activo = peticion.Activo
        };

        _db.Horarios.Add(entidad);
        await _db.SaveChangesAsync(ct);

        return Ok(await ObtenerDtoAsync(entidad.Id, ct));
    }

    [HttpPut("{id:int}")]
    [Authorize(Policy = Politicas.Admin)]
    public async Task<ActionResult<HorarioDto>> Actualizar(
        int id,
        HorarioRequest peticion,
        CancellationToken ct)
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

        var entidad = await _db.Horarios.FindAsync([id], ct)
                      ?? throw new NoEncontradoException("Horario", id);

        await VerificarSolapeAsync(peticion, id, ct);

        entidad.DoctorId = peticion.DoctorId;
        entidad.DiaSemana = peticion.DiaSemana;
        entidad.HoraInicio = peticion.HoraInicio;
        entidad.HoraFin = peticion.HoraFin;
        entidad.IntervaloMin = peticion.IntervaloMin;
        entidad.Activo = peticion.Activo;

        await _db.SaveChangesAsync(ct);

        return Ok(await ObtenerDtoAsync(id, ct));
    }

    [HttpDelete("{id:int}")]
    [Authorize(Policy = Politicas.Admin)]
    public async Task<IActionResult> Eliminar(int id, CancellationToken ct)
    {
        var entidad = await _db.Horarios.FindAsync([id], ct)
                      ?? throw new NoEncontradoException("Horario", id);

        _db.Horarios.Remove(entidad);
        await _db.SaveChangesAsync(ct);

        return NoContent();
    }

    private async Task VerificarSolapeAsync(HorarioRequest peticion, int? excluirId, CancellationToken ct)
    {
        var solapa = await _db.Horarios.AnyAsync(
            h => h.DoctorId == peticion.DoctorId
                 && h.DiaSemana == peticion.DiaSemana
                 && h.Activo
                 && (excluirId == null || h.Id != excluirId)
                 && h.HoraInicio < peticion.HoraFin
                 && h.HoraFin > peticion.HoraInicio,
            ct);

        if (solapa)
        {
            throw new ConflictoException("El horario se solapa con otro ya configurado para ese doctor.", "HORARIO_SOLAPADO");
        }
    }

    private Task<HorarioDto> ObtenerDtoAsync(int id, CancellationToken ct) =>
        _db.Horarios
            .AsNoTracking()
            .Where(h => h.Id == id)
            .Select(h => new HorarioDto(
                h.Id,
                h.DoctorId,
                h.Doctor.User.Nombre,
                h.DiaSemana,
                h.HoraInicio,
                h.HoraFin,
                h.IntervaloMin,
                h.Activo))
            .FirstAsync(ct);
}
