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
[Route("api/consultorios")]
public sealed class ConsultoriosController : ControllerBase
{
    private readonly ClinicaDbContext _db;
    private readonly IValidator<ConsultorioRequest> _validador;

    public ConsultoriosController(ClinicaDbContext db, IValidator<ConsultorioRequest> validador)
    {
        _db = db;
        _validador = validador;
    }

    [HttpGet]
    public async Task<ActionResult<PagedResult<ConsultorioDto>>> Listar(
        [FromQuery] string? busqueda,
        [FromQuery] bool? activo,
        [FromQuery] int pagina = 1,
        [FromQuery] int tamano = 20,
        CancellationToken ct = default)
    {
        var (p, t, saltar) = Paginacion.Normalizar(pagina, tamano);

        var query = _db.Consultorios.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(busqueda))
        {
            query = query.Where(c => c.Nombre.Contains(busqueda));
        }

        if (activo is not null)
        {
            query = query.Where(c => c.Activo == activo);
        }

        var total = await query.CountAsync(ct);

        var items = await query
            .OrderBy(c => c.Nombre)
            .Skip(saltar)
            .Take(t)
            .Select(c => new ConsultorioDto(c.Id, c.Nombre, c.Piso, c.Activo))
            .ToListAsync(ct);

        return Ok(new PagedResult<ConsultorioDto>(items, total, p, t));
    }

    [HttpPost]
    [Authorize(Policy = Politicas.Admin)]
    public async Task<ActionResult<ConsultorioDto>> Crear(ConsultorioRequest peticion, CancellationToken ct)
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

        if (await _db.Consultorios.AnyAsync(c => c.Nombre == nombre, ct))
        {
            throw new ConflictoException("Ya existe un consultorio con ese nombre.", "DUPLICADO");
        }

        var entidad = new Consultorio { Nombre = nombre, Piso = peticion.Piso?.Trim(), Activo = peticion.Activo };

        _db.Consultorios.Add(entidad);
        await _db.SaveChangesAsync(ct);

        return Ok(new ConsultorioDto(entidad.Id, entidad.Nombre, entidad.Piso, entidad.Activo));
    }

    [HttpPut("{id:int}")]
    [Authorize(Policy = Politicas.Admin)]
    public async Task<ActionResult<ConsultorioDto>> Actualizar(
        int id,
        ConsultorioRequest peticion,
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

        var entidad = await _db.Consultorios.FindAsync([id], ct)
                      ?? throw new NoEncontradoException("Consultorio", id);

        var nombre = peticion.Nombre.Trim();

        if (await _db.Consultorios.AnyAsync(c => c.Nombre == nombre && c.Id != id, ct))
        {
            throw new ConflictoException("Ya existe un consultorio con ese nombre.", "DUPLICADO");
        }

        entidad.Nombre = nombre;
        entidad.Piso = peticion.Piso?.Trim();
        entidad.Activo = peticion.Activo;

        await _db.SaveChangesAsync(ct);

        return Ok(new ConsultorioDto(entidad.Id, entidad.Nombre, entidad.Piso, entidad.Activo));
    }

    [HttpDelete("{id:int}")]
    [Authorize(Policy = Politicas.Admin)]
    public async Task<IActionResult> Eliminar(int id, CancellationToken ct)
    {
        var entidad = await _db.Consultorios.FindAsync([id], ct)
                      ?? throw new NoEncontradoException("Consultorio", id);

        if (await _db.Turnos.AnyAsync(t => t.ConsultorioId == id, ct))
        {
            entidad.Activo = false;
        }
        else
        {
            _db.Consultorios.Remove(entidad);
        }

        await _db.SaveChangesAsync(ct);
        return NoContent();
    }
}
