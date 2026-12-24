using FluentValidation;
using TurnosClinica.Api.Dtos.Turnos;

namespace TurnosClinica.Api.Validators;

public sealed class TurnoRequestValidator : AbstractValidator<TurnoRequest>
{
    public TurnoRequestValidator()
    {
        RuleFor(x => x.DoctorId)
            .GreaterThan(0)
            .WithMessage("Debe seleccionar un doctor.");

        RuleFor(x => x.ServicioId)
            .GreaterThan(0)
            .WithMessage("Debe seleccionar un servicio.");

        RuleFor(x => x.FechaInicio)
            .NotEmpty()
            .Must(fecha => fecha != default)
            .WithMessage("Debe indicar una fecha válida.");

        RuleFor(x => x.MotivoConsulta)
            .MaximumLength(500)
            .When(x => !string.IsNullOrWhiteSpace(x.MotivoConsulta));

        RuleFor(x => x.Notas)
            .MaximumLength(1000)
            .When(x => !string.IsNullOrWhiteSpace(x.Notas));
    }
}
