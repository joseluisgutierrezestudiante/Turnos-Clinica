using FluentValidation;
using TurnosClinica.Api.Dtos.Catalogos;

namespace TurnosClinica.Api.Validators;

public sealed class EspecialidadRequestValidator : AbstractValidator<EspecialidadRequest>
{
    public EspecialidadRequestValidator()
    {
        RuleFor(x => x.Nombre).NotEmpty().MaximumLength(120);
        RuleFor(x => x.Descripcion).MaximumLength(500);
    }
}

public sealed class ConsultorioRequestValidator : AbstractValidator<ConsultorioRequest>
{
    public ConsultorioRequestValidator()
    {
        RuleFor(x => x.Nombre).NotEmpty().MaximumLength(80);
        RuleFor(x => x.Piso).MaximumLength(40);
    }
}

public sealed class ServicioRequestValidator : AbstractValidator<ServicioRequest>
{
    public ServicioRequestValidator()
    {
        RuleFor(x => x.Nombre).NotEmpty().MaximumLength(150);
        RuleFor(x => x.Descripcion).MaximumLength(500);
        RuleFor(x => x.DuracionMin).InclusiveBetween(10, 240);
        RuleFor(x => x.Precio).GreaterThanOrEqualTo(0).PrecisionScale(10, 2, true);
    }
}

public sealed class HorarioRequestValidator : AbstractValidator<HorarioRequest>
{
    public HorarioRequestValidator()
    {
        RuleFor(x => x.DoctorId).GreaterThan(0);
        RuleFor(x => x.HoraInicio).LessThan(x => x.HoraFin)
            .WithMessage("La hora de inicio debe ser menor que la hora de fin.");
        RuleFor(x => x.IntervaloMin).InclusiveBetween(10, 120);
        RuleFor(x => x.DiaSemana).IsInEnum();
    }
}
