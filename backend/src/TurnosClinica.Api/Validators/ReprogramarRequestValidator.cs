using FluentValidation;
using TurnosClinica.Api.Dtos.Turnos;

namespace TurnosClinica.Api.Validators;

public sealed class ReprogramarRequestValidator : AbstractValidator<ReprogramarRequest>
{
    public ReprogramarRequestValidator()
    {
        RuleFor(x => x.FechaInicio)
            .NotEmpty()
            .Must(fecha => fecha != default)
            .WithMessage("Debe indicar una fecha válida.");
    }
}
