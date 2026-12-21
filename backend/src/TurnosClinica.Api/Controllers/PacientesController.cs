using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TurnosClinica.Api.Authorization;
using TurnosClinica.Api.Dtos.Common;
using TurnosClinica.Api.Dtos.Personas;
using TurnosClinica.Api.Extensions;
using TurnosClinica.Api.Services;
using TurnosClinica.Domain.Entities;
using TurnosClinica.Domain.Enums;
using TurnosClinica.Domain.Exceptions;
using TurnosClinica.Infrastructure.Data;

namespace TurnosClinica.Api.Controllers;

[ApiController]
[Route("api/pacientes")]
public sealed class PacientesController : ControllerBase
{
    private readonly ClinicaDbContext _db;
    private readonly IValidator<PacienteRequest> _validador;

    public PacientesController(ClinicaDbContext db, IValidator<PacienteRequest> validador)
    {
        _db = db;
        _validador = validador;
    }

    [HttpGet]
    [Authorize(Policy = Politicas.Clinica)]
    public async Task<ActionResult<PagedResult<PacienteDto>>> Listar(
        [FromQuery] string? busqueda,
        [FromQuery] bool? activo,
        [FromQuery] int pagina = 1,
        [FromQuery] int tamano = 20,
        CancellationToken ct = default)
    {
        var (p, t, saltar) = Paginacion.Normalizar(pagina, tamano);

        var query = _db.Pacientes.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(busqueda))
        {
            query = query.Where(x =>
                x.Nombre.Contains(busqueda) ||
                (x.Apellidos != null && x.Apellidos.Contains(busqueda)) ||
                x.NumeroHistoria.Contains(busqueda));
        }

        if (activo is not null)
        {
            query = query.Where(x => x.Activo == activo);
        }

        var total = await query.CountAsync(ct);

        var items = await query
            .OrderBy(x => x.Apellidos)
            .ThenBy(x => x.Nombre)
            .Skip(saltar)
            .Take(t)
            .Select(x => new PacienteDto(
                x.Id, x.UserId, x.NumeroHistoria, x.Nombre, x.Apellidos, x.FechaNacimiento,
                x.Genero, x.Telefono, x.Email, x.ObraSocial, x.Alergias, x.Notas, x.Activo))
            .ToListAsync(ct);

        return Ok(new PagedResult<PacienteDto>(items, total, p, t));
    }

    [HttpGet("mi-perfil")]
    public async Task<ActionResult<PacienteDto>> MiPerfil(CancellationToken ct)
    {
        var pacienteId = User.PacienteId()
            ?? throw new NoAutorizadoException("El usuario no tiene ficha de paciente.");

        return Ok(await ObtenerPorIdAsync(pacienteId, ct));
    }

    [HttpGet("{id:int}")]
    [Authorize(Policy = Politicas.Clinica)]
    public async Task<ActionResult<PacienteDto>> Obtener(int id, CancellationToken ct) =>
        Ok(await ObtenerPorIdAsync(id, ct));

    [HttpPost]
    [Authorize(Policy = Politicas.Staff)]
    public async Task<ActionResult<PacienteDto>> Crear(PacienteRequest peticion, CancellationToken ct)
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

        var entidad = new Paciente
        {
            Nombre = peticion.Nombre.Trim(),
            Apellidos = peticion.Apellidos?.Trim(),
            FechaNacimiento = peticion.FechaNacimiento,
            Genero = peticion.Genero,
            Telefono = peticion.Telefono?.Trim(),
            Email = peticion.Email?.Trim().ToLowerInvariant(),
            ObraSocial = peticion.ObraSocial?.Trim(),
            Alergias = peticion.Alergias?.Trim(),
            Notas = peticion.Notas?.Trim()
        };

        await NumeroHistoria.EjecutarAsync(_db, async (numero, token) =>
        {
            entidad.NumeroHistoria = $"HC-{numero:D6}";
            _db.Pacientes.Add(entidad);
            await _db.SaveChangesAsync(token);
        }, ct);

        return Ok(await ObtenerPorIdAsync(entidad.Id, ct));
    }

    [HttpPut("{id:int}")]
    [Authorize(Policy = Politicas.Staff)]
    public async Task<ActionResult<PacienteDto>> Actualizar(
        int id,
        PacienteRequest peticion,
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

        var entidad = await _db.Pacientes.FindAsync([id], ct)
                      ?? throw new NoEncontradoException("Paciente", id);

        entidad.Nombre = peticion.Nombre.Trim();
        entidad.Apellidos = peticion.Apellidos?.Trim();
        entidad.FechaNacimiento = peticion.FechaNacimiento;
        entidad.Genero = peticion.Genero;
        entidad.Telefono = peticion.Telefono?.Trim();
        entidad.Email = peticion.Email?.Trim().ToLowerInvariant();
        entidad.ObraSocial = peticion.ObraSocial?.Trim();
        entidad.Alergias = peticion.Alergias?.Trim();
        entidad.Notas = peticion.Notas?.Trim();

        await _db.SaveChangesAsync(ct);

        return Ok(await ObtenerPorIdAsync(id, ct));
    }

    [HttpDelete("{id:int}")]
    [Authorize(Policy = Politicas.Staff)]
    public async Task<IActionResult> Desactivar(int id, CancellationToken ct)
    {
        var entidad = await _db.Pacientes.FindAsync([id], ct)
                      ?? throw new NoEncontradoException("Paciente", id);

        entidad.Activo = false;
        await _db.SaveChangesAsync(ct);

        return NoContent();
    }

    private async Task<PacienteDto> ObtenerPorIdAsync(int id, CancellationToken ct) =>
        await _db.Pacientes
            .AsNoTracking()
            .Where(x => x.Id == id)
            .Select(x => new PacienteDto(
                x.Id, x.UserId, x.NumeroHistoria, x.Nombre, x.Apellidos, x.FechaNacimiento,
                x.Genero, x.Telefono, x.Email, x.ObraSocial, x.Alergias, x.Notas, x.Activo))
            .FirstOrDefaultAsync(ct)
        ?? throw new NoEncontradoException("Paciente", id);
}
