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
[Route("api/servicios")]
public sealed class ServiciosController : ControllerBase
{
    private readonly ClinicaDbContext _db;
    private readonly IValidator<ServicioRequest> _validador;

    public ServiciosController(ClinicaDbContext db, IValidator<ServicioRequest> validador)
    {
        _db = db;
        _validador = validador;
    }

    [HttpGet]
    public async Task<ActionResult<PagedResult<ServicioDto>>> Listar(
        [FromQuery] string? busqueda,
        [FromQuery] int? especialidadId,
        [FromQuery] bool? activo,
        [FromQuery] int pagina = 1,
        [FromQuery] int tamano = 20,
        CancellationToken ct = default)
    {
        var (p, t, saltar) = Paginacion.Normalizar(pagina, tamano);

        var query = _db.Servicios.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(busqueda))
        {
            query = query.Where(s => s.Nombre.Contains(busqueda));
        }

        if (especialidadId is not null)
        {
            query = query.Where(s => s.EspecialidadId == especialidadId);
        }

        if (activo is not null)
        {
            query = query.Where(s => s.Activo == activo);
        }

        var total = await query.CountAsync(ct);

        var items = await query
            .OrderBy(s => s.Nombre)
            .Skip(saltar)
            .Take(t)
            .Select(s => new ServicioDto(
                s.Id,
                s.Nombre,
                s.Descripcion,
                s.EspecialidadId,
                s.Especialidad != null ? s.Especialidad.Nombre : null,
                s.DuracionMin,
                s.Precio,
                s.Activo))
            .ToListAsync(ct);

        return Ok(new PagedResult<ServicioDto>(items, total, p, t));
    }

    [HttpPost]
    [Authorize(Policy = Politicas.Admin)]
    public async Task<ActionResult<ServicioDto>> Crear(ServicioRequest peticion, CancellationToken ct)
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

        if (await _db.Servicios.AnyAsync(s => s.Nombre == nombre, ct))
        {
            throw new ConflictoException("Ya existe un servicio con ese nombre.", "DUPLICADO");
        }

        if (peticion.EspecialidadId is not null &&
            !await _db.Especialidades.AnyAsync(e => e.Id == peticion.EspecialidadId, ct))
        {
            throw new NoEncontradoException("Especialidad", peticion.EspecialidadId);
        }

        var entidad = new Servicio
        {
            Nombre = nombre,
            Descripcion = peticion.Descripcion?.Trim(),
            EspecialidadId = peticion.EspecialidadId,
            DuracionMin = peticion.DuracionMin,
            Precio = peticion.Precio,
            Activo = peticion.Activo
        };

        _db.Servicios.Add(entidad);
        await _db.SaveChangesAsync(ct);

        return Ok(new ServicioDto(
            entidad.Id, entidad.Nombre, entidad.Descripcion, entidad.EspecialidadId,
            null, entidad.DuracionMin, entidad.Precio, entidad.Activo));
    }

    [HttpPut("{id:int}")]
    [Authorize(Policy = Politicas.Admin)]
    public async Task<ActionResult<ServicioDto>> Actualizar(
        int id,
        ServicioRequest peticion,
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

        var entidad = await _db.Servicios.FindAsync([id], ct)
                      ?? throw new NoEncontradoException("Servicio", id);

        var nombre = peticion.Nombre.Trim();

        if (await _db.Servicios.AnyAsync(s => s.Nombre == nombre && s.Id != id, ct))
        {
            throw new ConflictoException("Ya existe un servicio con ese nombre.", "DUPLICADO");
        }

        if (peticion.EspecialidadId is not null &&
            !await _db.Especialidades.AnyAsync(e => e.Id == peticion.EspecialidadId, ct))
        {
            throw new NoEncontradoException("Especialidad", peticion.EspecialidadId);
        }

        entidad.Nombre = nombre;
        entidad.Descripcion = peticion.Descripcion?.Trim();
        entidad.EspecialidadId = peticion.EspecialidadId;
        entidad.DuracionMin = peticion.DuracionMin;
        entidad.Precio = peticion.Precio;
        entidad.Activo = peticion.Activo;

        await _db.SaveChangesAsync(ct);

        var nombreEspecialidad = await _db.Especialidades
            .Where(e => e.Id == entidad.EspecialidadId)
            .Select(e => e.Nombre)
            .FirstOrDefaultAsync(ct);

        return Ok(new ServicioDto(
            entidad.Id, entidad.Nombre, entidad.Descripcion, entidad.EspecialidadId,
            nombreEspecialidad, entidad.DuracionMin, entidad.Precio, entidad.Activo));
    }

    [HttpDelete("{id:int}")]
    [Authorize(Policy = Politicas.Admin)]
    public async Task<IActionResult> Eliminar(int id, CancellationToken ct)
    {
        var entidad = await _db.Servicios.FindAsync([id], ct)
                      ?? throw new NoEncontradoException("Servicio", id);

        if (await _db.Turnos.AnyAsync(t => t.ServicioId == id, ct))
        {
            entidad.Activo = false;
        }
        else
        {
            _db.Servicios.Remove(entidad);
        }

        await _db.SaveChangesAsync(ct);
        return NoContent();
    }
}
