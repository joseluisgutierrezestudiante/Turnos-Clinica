using FluentValidation;

namespace TurnosClinica.Api.Validators;

public sealed class RegistroPacienteRequestValidator : AbstractValidator<Dtos.Auth.RegistroPacienteRequest>
{
    public RegistroPacienteRequestValidator()
    {
        RuleFor(x => x.Nombre).NotEmpty().MaximumLength(150);
        RuleFor(x => x.Apellidos).NotEmpty().MaximumLength(150);
        RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(200);
        RuleFor(x => x.Password)
            .NotEmpty()
            .MinimumLength(8)
            .MaximumLength(100)
            .Matches("[A-Z]").WithMessage("La contraseña debe incluir al menos una mayúscula.")
            .Matches("[a-z]").WithMessage("La contraseña debe incluir al menos una minúscula.")
            .Matches("[0-9]").WithMessage("La contraseña debe incluir al menos un número.");
        RuleFor(x => x.Telefono).MaximumLength(40);
        RuleFor(x => x.ObraSocial).MaximumLength(120);
        RuleFor(x => x.FechaNacimiento)
            .LessThan(DateTime.Today)
            .When(x => x.FechaNacimiento is not null);
    }
}
