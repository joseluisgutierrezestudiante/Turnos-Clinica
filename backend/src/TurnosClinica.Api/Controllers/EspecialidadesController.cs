using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TurnosClinica.Api.Authorization;
using TurnosClinica.Api.Dtos.Catalogos;
using TurnosClinica.Api.Dtos.Common;
using TurnosClinica.Domain.Entities;
using TurnosClinica.Domain.Exceptions;
using TurnosClinica.Infrastructure.Data;

namespace TurnosClinica.Api.Controllers;

[ApiController]
[Route("api/especialidades")]
public sealed class EspecialidadesController : ControllerBase
{
    private readonly ClinicaDbContext _db;
    private readonly IValidator<EspecialidadRequest> _validador;

    public EspecialidadesController(ClinicaDbContext db, IValidator<EspecialidadRequest> validador)
    {
        _db = db;
        _validador = validador;
    }

    [HttpGet]
    public async Task<ActionResult<PagedResult<EspecialidadDto>>> Listar(
        [FromQuery] string? busqueda,
        [FromQuery] bool? activo,
        [FromQuery] int pagina = 1,
        [FromQuery] int tamano = 20,
        CancellationToken ct = default)
    {
        var (p, t, saltar) = Paginacion.Normalizar(pagina, tamano);

        var query = _db.Especialidades.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(busqueda))
        {
            query = query.Where(e => e.Nombre.Contains(busqueda));
        }

        if (activo is not null)
        {
            query = query.Where(e => e.Activo == activo);
        }

        var total = await query.CountAsync(ct);

        var items = await query
            .OrderBy(e => e.Nombre)
            .Skip(saltar)
            .Take(t)
            .Select(e => new EspecialidadDto(e.Id, e.Nombre, e.Descripcion, e.Activo))
            .ToListAsync(ct);

        return Ok(new PagedResult<EspecialidadDto>(items, total, p, t));
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<EspecialidadDto>> Obtener(int id, CancellationToken ct)
    {
        var dto = await _db.Especialidades
            .AsNoTracking()
            .Where(e => e.Id == id)
            .Select(e => new EspecialidadDto(e.Id, e.Nombre, e.Descripcion, e.Activo))
            .FirstOrDefaultAsync(ct);

        if (dto is null)
        {
            throw new NoEncontradoException("Especialidad", id);
        }

        return Ok(dto);
    }

    [HttpPost]
    [Authorize(Policy = Politicas.Admin)]
    public async Task<ActionResult<EspecialidadDto>> Crear(EspecialidadRequest peticion, CancellationToken ct)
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

        var nombre = peticion.Nombre.Trim();

        if (await _db.Especialidades.AnyAsync(e => e.Nombre == nombre, ct))
        {
            throw new ConflictoException("Ya existe una especialidad con ese nombre.", "DUPLICADO");
        }

        var entidad = new Especialidad
        {
            Nombre = nombre,
            Descripcion = peticion.Descripcion?.Trim(),
            Activo = peticion.Activo
        };

        _db.Especialidades.Add(entidad);
        await _db.SaveChangesAsync(ct);

        var dto = new EspecialidadDto(entidad.Id, entidad.Nombre, entidad.Descripcion, entidad.Activo);
        return CreatedAtAction(nameof(Obtener), new { id = entidad.Id }, dto);
    }

    [HttpPut("{id:int}")]
    [Authorize(Policy = Politicas.Admin)]
    public async Task<ActionResult<EspecialidadDto>> Actualizar(
        int id,
        EspecialidadRequest peticion,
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

        var entidad = await _db.Especialidades.FindAsync([id], ct)
                      ?? throw new NoEncontradoException("Especialidad", id);

        var nombre = peticion.Nombre.Trim();

        if (await _db.Especialidades.AnyAsync(e => e.Nombre == nombre && e.Id != id, ct))
        {
            throw new ConflictoException("Ya existe una especialidad con ese nombre.", "DUPLICADO");
        }

        entidad.Nombre = nombre;
        entidad.Descripcion = peticion.Descripcion?.Trim();
        entidad.Activo = peticion.Activo;

        await _db.SaveChangesAsync(ct);

        return Ok(new EspecialidadDto(entidad.Id, entidad.Nombre, entidad.Descripcion, entidad.Activo));
    }

    [HttpDelete("{id:int}")]
    [Authorize(Policy = Politicas.Admin)]
    public async Task<IActionResult> Eliminar(int id, CancellationToken ct)
    {
        var entidad = await _db.Especialidades.FindAsync([id], ct)
                      ?? throw new NoEncontradoException("Especialidad", id);

        var enUso = await _db.Doctores.AnyAsync(d => d.EspecialidadId == id, ct)
                    || await _db.Servicios.AnyAsync(s => s.EspecialidadId == id, ct);

        if (enUso)
        {
            entidad.Activo = false;
        }
        else
        {
            _db.Especialidades.Remove(entidad);
        }

        await _db.SaveChangesAsync(ct);
        return NoContent();
    }
}
