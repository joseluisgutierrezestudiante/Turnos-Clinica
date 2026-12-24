using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TurnosClinica.Api.Authorization;
using TurnosClinica.Api.Dtos.Common;
using TurnosClinica.Api.Dtos.Turnos;
using TurnosClinica.Api.Extensions;
using TurnosClinica.Api.Services;
using TurnosClinica.Api.Validators;
using TurnosClinica.Domain.Enums;
using TurnosClinica.Domain.Exceptions;
using TurnosClinica.Domain.Interfaces;

namespace TurnosClinica.Api.Controllers;

[ApiController]
[Route("api/turnos")]
public sealed class TurnosController : ControllerBase
{
    private readonly TurnosService _turnos;
    private readonly IValidator<TurnoRequest> _turnoValidator;
    private readonly IValidator<ReprogramarRequest> _reprogramarValidator;
    private readonly IValidator<CancelarRequest> _cancelarValidator;

    public TurnosController(
        TurnosService turnos,
        IValidator<TurnoRequest> turnoValidator,
        IValidator<ReprogramarRequest> reprogramarValidator,
        IValidator<CancelarRequest> cancelarValidator)
    {
        _turnos = turnos;
        _turnoValidator = turnoValidator;
        _reprogramarValidator = reprogramarValidator;
        _cancelarValidator = cancelarValidator;
    }

    [HttpGet]
    public async Task<ActionResult<PagedResult<TurnoDto>>> Listar(
        [FromQuery] DateTime? desde,
        [FromQuery] DateTime? hasta,
        [FromQuery] int? doctorId,
        [FromQuery] int? pacienteId,
        [FromQuery] EstadoTurno? estado,
        [FromQuery] string? busqueda,
        [FromQuery] int pagina = 1,
        [FromQuery] int tamano = 20,
        CancellationToken ct = default)
    {
        var inicio = desde ?? DateTime.Today;
        var fin = hasta ?? inicio.AddDays(30);

        if (fin <= inicio)
        {
            throw new ValidacionException("El rango de fechas es inválido.", "RANGO_INVALIDO");
        }

        var filtro = new FiltroTurnos(inicio, fin, doctorId, pacienteId, estado, busqueda);

        return Ok(await _turnos.ListarAsync(filtro, pagina, tamano, Actor(), ct));
    }

    [HttpGet("disponibles")]
    public async Task<ActionResult<IReadOnlyList<SlotDto>>> Disponibles(
        [FromQuery] int doctorId,
        [FromQuery] int servicioId,
        [FromQuery] DateTime fecha,
        CancellationToken ct)
    {
        if (fecha == default)
        {
            throw new ValidacionException("Debe indicar la fecha.", "FECHA_REQUERIDA");
        }

        return Ok(await _turnos.DisponiblesAsync(doctorId, servicioId, fecha, ct));
    }

    [HttpPost]
    public async Task<ActionResult<TurnoDto>> Crear(TurnoRequest peticion, CancellationToken ct)
    {
        var validacion = await _turnoValidator.ValidateAsync(peticion, ct);

        if (!validacion.IsValid)
        {
            foreach (var error in validacion.Errors)
            {
                ModelState.AddModelError(error.PropertyName, error.ErrorMessage);
            }

            return ValidationProblem(ModelState);
        }

        return Ok(await _turnos.AgendarAsync(peticion, Actor(), ct));
    }

    [HttpPatch("{id:int}/confirmar")]
    [Authorize(Policy = Politicas.Clinica)]
    public async Task<ActionResult<TurnoDto>> Confirmar(int id, CancellationToken ct) =>
        Ok(await _turnos.ConfirmarAsync(id, Actor(), ct));

    [HttpPatch("{id:int}/cancelar")]
    public async Task<ActionResult<TurnoDto>> Cancelar(
        int id,
        CancelarRequest peticion,
        CancellationToken ct)
    {
        var validacion = await _cancelarValidator.ValidateAsync(peticion, ct);

        if (!validacion.IsValid)
        {
            foreach (var error in validacion.Errors)
            {
                ModelState.AddModelError(error.PropertyName, error.ErrorMessage);
            }

            return ValidationProblem(ModelState);
        }

        return Ok(await _turnos.CancelarAsync(id, peticion, Actor(), ct));
    }

    [HttpPatch("{id:int}/reprogramar")]
    [Authorize(Policy = Politicas.Clinica)]
    public async Task<ActionResult<TurnoDto>> Reprogramar(
        int id,
        ReprogramarRequest peticion,
        CancellationToken ct)
    {
        var validacion = await _reprogramarValidator.ValidateAsync(peticion, ct);

        if (!validacion.IsValid)
        {
            foreach (var error in validacion.Errors)
            {
                ModelState.AddModelError(error.PropertyName, error.ErrorMessage);
            }

            return ValidationProblem(ModelState);
        }

        return Ok(await _turnos.ReprogramarAsync(id, peticion, Actor(), ct));
    }

    [HttpPatch("{id:int}/atender")]
    [Authorize(Policy = Politicas.Clinica)]
    public async Task<ActionResult<TurnoDto>> Atender(int id, CancellationToken ct) =>
        Ok(await _turnos.AtenderAsync(id, Actor(), ct));

    [HttpPatch("{id:int}/no-asistio")]
    [Authorize(Policy = Politicas.Clinica)]
    public async Task<ActionResult<TurnoDto>> NoAsistio(int id, CancellationToken ct) =>
        Ok(await _turnos.NoAsistioAsync(id, Actor(), ct));

    private ActorSesion Actor() =>
        new(User.UsuarioId(), User.Rol(), User.DoctorId(), User.PacienteId());
}
