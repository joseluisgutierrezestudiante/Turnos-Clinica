using FluentValidation;
using TurnosClinica.Api.Dtos.Turnos;

namespace TurnosClinica.Api.Validators;

public sealed class CancelarRequestValidator : AbstractValidator<CancelarRequest>
{
    public CancelarRequestValidator()
    {
        RuleFor(x => x.Motivo)
            .NotEmpty()
            .WithMessage("El motivo de cancelación es obligatorio.")
            .MaximumLength(500);
    }
}
