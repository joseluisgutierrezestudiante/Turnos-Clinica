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
[Route("api/doctores")]
public sealed class DoctoresController : ControllerBase
{
    private readonly ClinicaDbContext _db;
    private readonly IValidator<DoctorRequest> _validador;

    public DoctoresController(ClinicaDbContext db, IValidator<DoctorRequest> validador)
    {
        _db = db;
        _validador = validador;
    }

    [HttpGet]
    public async Task<ActionResult<PagedResult<DoctorDto>>> Listar(
        [FromQuery] string? busqueda,
        [FromQuery] int? especialidadId,
        [FromQuery] bool? activo,
        [FromQuery] int pagina = 1,
        [FromQuery] int tamano = 20,
        CancellationToken ct = default)
    {
        var (p, t, saltar) = Paginacion.Normalizar(pagina, tamano);

        var query = _db.Doctores.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(busqueda))
        {
            query = query.Where(d => d.User.Nombre.Contains(busqueda));
        }

        if (especialidadId is not null)
        {
            query = query.Where(d => d.EspecialidadId == especialidadId);
        }

        if (activo is not null)
        {
            query = query.Where(d => d.Activo == activo);
        }

        var total = await query.CountAsync(ct);

        var items = await query
            .OrderBy(d => d.User.Nombre)
            .Skip(saltar)
            .Take(t)
            .Select(d => new DoctorDto(
                d.Id,
                d.UserId,
                d.User.Nombre,
                d.User.Email,
                d.User.Telefono,
                d.EspecialidadId,
                d.Especialidad != null ? d.Especialidad.Nombre : null,
                d.Matricula,
                d.Activo && d.User.Activo))
            .ToListAsync(ct);

        return Ok(new PagedResult<DoctorDto>(items, total, p, t));
    }

    [HttpPost]
    [Authorize(Policy = Politicas.Admin)]
    public async Task<ActionResult<DoctorDto>> Crear(DoctorRequest peticion, CancellationToken ct)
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

        if (string.IsNullOrWhiteSpace(peticion.Password))
        {
            throw new ValidacionException("La contraseña es obligatoria al crear un doctor.", "PASSWORD_REQUERIDA");
        }

        var email = peticion.Email.Trim().ToLowerInvariant();

        if (await _db.Usuarios.AnyAsync(u => u.Email == email, ct))
        {
            throw new ConflictoException("El email ya está registrado.", "EMAIL_DUPLICADO");
        }

        if (peticion.EspecialidadId is not null &&
            !await _db.Especialidades.AnyAsync(e => e.Id == peticion.EspecialidadId, ct))
        {
            throw new NoEncontradoException("Especialidad", peticion.EspecialidadId);
        }

        var doctor = new Doctor
        {
            User = new User
            {
                Nombre = peticion.Nombre.Trim(),
                Email = email,
                Telefono = peticion.Telefono?.Trim(),
                Rol = Rol.DOCTOR,
                Activo = peticion.Activo,
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(peticion.Password, workFactor: 11)
            },
            EspecialidadId = peticion.EspecialidadId,
            Matricula = peticion.Matricula?.Trim(),
            Activo = peticion.Activo
        };

        _db.Doctores.Add(doctor);
        await _db.SaveChangesAsync(ct);

        var especialidad = await _db.Especialidades
            .Where(e => e.Id == doctor.EspecialidadId)
            .Select(e => e.Nombre)
            .FirstOrDefaultAsync(ct);

        return Ok(new DoctorDto(
            doctor.Id, doctor.UserId, doctor.User.Nombre, doctor.User.Email, doctor.User.Telefono,
            doctor.EspecialidadId, especialidad, doctor.Matricula, doctor.Activo));
    }

    [HttpPut("{id:int}")]
    [Authorize(Policy = Politicas.Admin)]
    public async Task<ActionResult<DoctorDto>> Actualizar(
        int id,
        DoctorRequest peticion,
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

        var doctor = await _db.Doctores
            .Include(d => d.User)
            .FirstOrDefaultAsync(d => d.Id == id, ct)
            ?? throw new NoEncontradoException("Doctor", id);

        var email = peticion.Email.Trim().ToLowerInvariant();

        if (await _db.Usuarios.AnyAsync(u => u.Email == email && u.Id != doctor.UserId, ct))
        {
            throw new ConflictoException("El email ya está registrado.", "EMAIL_DUPLICADO");
        }

        if (peticion.EspecialidadId is not null &&
            !await _db.Especialidades.AnyAsync(e => e.Id == peticion.EspecialidadId, ct))
        {
            throw new NoEncontradoException("Especialidad", peticion.EspecialidadId);
        }

        doctor.User.Nombre = peticion.Nombre.Trim();
        doctor.User.Email = email;
        doctor.User.Telefono = peticion.Telefono?.Trim();
        doctor.User.Activo = peticion.Activo;
        doctor.EspecialidadId = peticion.EspecialidadId;
        doctor.Matricula = peticion.Matricula?.Trim();
        doctor.Activo = peticion.Activo;

        if (!string.IsNullOrWhiteSpace(peticion.Password))
        {
            doctor.User.PasswordHash = BCrypt.Net.BCrypt.HashPassword(peticion.Password, workFactor: 11);
        }

        await _db.SaveChangesAsync(ct);

        var especialidad = await _db.Especialidades
            .Where(e => e.Id == doctor.EspecialidadId)
            .Select(e => e.Nombre)
            .FirstOrDefaultAsync(ct);

        return Ok(new DoctorDto(
            doctor.Id, doctor.UserId, doctor.User.Nombre, doctor.User.Email, doctor.User.Telefono,
            doctor.EspecialidadId, especialidad, doctor.Matricula, doctor.Activo));
    }

    [HttpDelete("{id:int}")]
    [Authorize(Policy = Politicas.Admin)]
    public async Task<IActionResult> Desactivar(int id, CancellationToken ct)
    {
        var doctor = await _db.Doctores
            .Include(d => d.User)
            .FirstOrDefaultAsync(d => d.Id == id, ct)
            ?? throw new NoEncontradoException("Doctor", id);

        doctor.Activo = false;
        doctor.User.Activo = false;

        await _db.SaveChangesAsync(ct);
        return NoContent();
    }
}
