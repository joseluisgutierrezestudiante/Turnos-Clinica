using FluentValidation;
using TurnosClinica.Api.Dtos.Ausencias;

namespace TurnosClinica.Api.Validators;

public sealed class AusenciaRequestValidator : AbstractValidator<AusenciaRequest>
{
    public AusenciaRequestValidator()
    {
        RuleFor(x => x.Desde).NotEmpty();
        RuleFor(x => x.Hasta)
            .GreaterThan(x => x.Desde)
            .WithMessage("La fecha de fin debe ser posterior a la de inicio.");
        RuleFor(x => x.Hasta)
            .Must((peticion, hasta) => hasta - peticion.Desde <= TimeSpan.FromDays(90))
            .WithMessage("La ausencia no puede superar los 90 días.");
        RuleFor(x => x.Tipo).IsInEnum();
        RuleFor(x => x.Motivo).MaximumLength(500);
    }
}
