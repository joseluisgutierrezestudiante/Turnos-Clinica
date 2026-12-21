using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TurnosClinica.Api.Authorization;
using TurnosClinica.Api.Dtos.Common;
using TurnosClinica.Api.Dtos.Personas;
using TurnosClinica.Domain.Entities;
using TurnosClinica.Domain.Enums;
using TurnosClinica.Domain.Exceptions;
using TurnosClinica.Infrastructure.Data;

namespace TurnosClinica.Api.Controllers;

[ApiController]
[Route("api/usuarios")]
[Authorize(Policy = Politicas.Admin)]
public sealed class UsuariosController : ControllerBase
{
    private readonly ClinicaDbContext _db;
    private readonly IValidator<UsuarioRequest> _validadorCrear;
    private readonly IValidator<UsuarioUpdateRequest> _validadorEditar;
    private readonly IValidator<CambiarPasswordRequest> _validadorPassword;

    public UsuariosController(
        ClinicaDbContext db,
        IValidator<UsuarioRequest> validadorCrear,
        IValidator<UsuarioUpdateRequest> validadorEditar,
        IValidator<CambiarPasswordRequest> validadorPassword)
    {
        _db = db;
        _validadorCrear = validadorCrear;
        _validadorEditar = validadorEditar;
        _validadorPassword = validadorPassword;
    }

    [HttpGet]
    public async Task<ActionResult<PagedResult<UsuarioDto>>> Listar(
        [FromQuery] string? busqueda,
        [FromQuery] Rol? rol,
        [FromQuery] bool? activo,
        [FromQuery] int pagina = 1,
        [FromQuery] int tamano = 20,
        CancellationToken ct = default)
    {
        var (p, t, saltar) = Paginacion.Normalizar(pagina, tamano);

        var query = _db.Usuarios.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(busqueda))
        {
            query = query.Where(u => u.Nombre.Contains(busqueda) || u.Email.Contains(busqueda));
        }

        if (rol is not null)
        {
            query = query.Where(u => u.Rol == rol);
        }

        if (activo is not null)
        {
            query = query.Where(u => u.Activo == activo);
        }

        var total = await query.CountAsync(ct);

        var items = await query
            .OrderBy(u => u.Nombre)
            .Skip(saltar)
            .Take(t)
            .Select(u => new UsuarioDto(
                u.Id, u.Nombre, u.Email, u.Telefono, u.Rol, u.Activo, u.UltimoAcceso, u.CreatedAt))
            .ToListAsync(ct);

        return Ok(new PagedResult<UsuarioDto>(items, total, p, t));
    }

    [HttpPost]
    public async Task<ActionResult<UsuarioDto>> Crear(UsuarioRequest peticion, CancellationToken ct)
    {
        var validacion = await _validadorCrear.ValidateAsync(peticion, ct);

        if (!validacion.IsValid)
        {
            foreach (var error in validacion.Errors)
            {
                ModelState.AddModelError(error.PropertyName, error.ErrorMessage);
            }

            return ValidationProblem(ModelState);
        }

        var email = peticion.Email.Trim().ToLowerInvariant();

        if (await _db.Usuarios.AnyAsync(u => u.Email == email, ct))
        {
            throw new ConflictoException("El email ya está registrado.", "EMAIL_DUPLICADO");
        }

        var entidad = new User
        {
            Nombre = peticion.Nombre.Trim(),
            Email = email,
            Telefono = peticion.Telefono?.Trim(),
            Rol = peticion.Rol,
            Activo = true,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(peticion.Password, workFactor: 11)
        };

        _db.Usuarios.Add(entidad);
        await _db.SaveChangesAsync(ct);

        return Ok(new UsuarioDto(
            entidad.Id, entidad.Nombre, entidad.Email, entidad.Telefono, entidad.Rol,
            entidad.Activo, entidad.UltimoAcceso, entidad.CreatedAt));
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<UsuarioDto>> Actualizar(
        int id,
        UsuarioUpdateRequest peticion,
        CancellationToken ct)
    {
        var validacion = await _validadorEditar.ValidateAsync(peticion, ct);

        if (!validacion.IsValid)
        {
            foreach (var error in validacion.Errors)
            {
                ModelState.AddModelError(error.PropertyName, error.ErrorMessage);
            }

            return ValidationProblem(ModelState);
        }

        var entidad = await _db.Usuarios.FindAsync([id], ct)
                      ?? throw new NoEncontradoException("Usuario", id);

        var email = peticion.Email.Trim().ToLowerInvariant();

        if (await _db.Usuarios.AnyAsync(u => u.Email == email && u.Id != id, ct))
        {
            throw new ConflictoException("El email ya está registrado.", "EMAIL_DUPLICADO");
        }

        entidad.Nombre = peticion.Nombre.Trim();
        entidad.Email = email;
        entidad.Telefono = peticion.Telefono?.Trim();
        entidad.Activo = peticion.Activo;

        if (!peticion.Activo)
        {
            var tokens = await _db.RefreshTokens
                .Where(r => r.UserId == id && r.RevocadoEn == null)
                .ToListAsync(ct);

            foreach (var token in tokens)
            {
                token.RevocadoEn = DateTime.UtcNow;
            }
        }

        await _db.SaveChangesAsync(ct);

        return Ok(new UsuarioDto(
            entidad.Id, entidad.Nombre, entidad.Email, entidad.Telefono, entidad.Rol,
            entidad.Activo, entidad.UltimoAcceso, entidad.CreatedAt));
    }

    [HttpPatch("{id:int}/password")]
    public async Task<IActionResult> CambiarPassword(
        int id,
        CambiarPasswordRequest peticion,
        CancellationToken ct)
    {
        var validacion = await _validadorPassword.ValidateAsync(peticion, ct);

        if (!validacion.IsValid)
        {
            foreach (var error in validacion.Errors)
            {
                ModelState.AddModelError(error.PropertyName, error.ErrorMessage);
            }

            return ValidationProblem(ModelState);
        }

        var entidad = await _db.Usuarios.FindAsync([id], ct)
                      ?? throw new NoEncontradoException("Usuario", id);

        entidad.PasswordHash = BCrypt.Net.BCrypt.HashPassword(peticion.Password, workFactor: 11);

        var tokens = await _db.RefreshTokens
            .Where(r => r.UserId == id && r.RevocadoEn == null)
            .ToListAsync(ct);

        foreach (var token in tokens)
        {
            token.RevocadoEn = DateTime.UtcNow;
        }

        await _db.SaveChangesAsync(ct);
        return NoContent();
    }
}
