using FluentValidation;
using TurnosClinica.Api.Dtos.Personas;
using TurnosClinica.Domain.Enums;

namespace TurnosClinica.Api.Validators;

public sealed class UsuarioRequestValidator : AbstractValidator<UsuarioRequest>
{
    public UsuarioRequestValidator()
    {
        RuleFor(x => x.Nombre).NotEmpty().MaximumLength(150);
        RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(200);
        RuleFor(x => x.Telefono).MaximumLength(40);
        RuleFor(x => x.Rol)
            .Must(r => r is Rol.ADMIN or Rol.RECEPCION)
            .WithMessage("Solo se pueden crear usuarios ADMIN o RECEPCION desde este endpoint.");
        RuleFor(x => x.Password)
            .NotEmpty()
            .MinimumLength(8)
            .MaximumLength(100)
            .Matches("[A-Z]").WithMessage("La contraseña debe incluir al menos una mayúscula.")
            .Matches("[a-z]").WithMessage("La contraseña debe incluir al menos una minúscula.")
            .Matches("[0-9]").WithMessage("La contraseña debe incluir al menos un número.");
    }
}

public sealed class UsuarioUpdateRequestValidator : AbstractValidator<UsuarioUpdateRequest>
{
    public UsuarioUpdateRequestValidator()
    {
        RuleFor(x => x.Nombre).NotEmpty().MaximumLength(150);
        RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(200);
        RuleFor(x => x.Telefono).MaximumLength(40);
    }
}

public sealed class CambiarPasswordRequestValidator : AbstractValidator<CambiarPasswordRequest>
{
    public CambiarPasswordRequestValidator()
    {
        RuleFor(x => x.Password)
            .NotEmpty()
            .MinimumLength(8)
            .MaximumLength(100)
            .Matches("[A-Z]").WithMessage("La contraseña debe incluir al menos una mayúscula.")
            .Matches("[a-z]").WithMessage("La contraseña debe incluir al menos una minúscula.")
            .Matches("[0-9]").WithMessage("La contraseña debe incluir al menos un número.");
    }
}

public sealed class DoctorRequestValidator : AbstractValidator<DoctorRequest>
{
    public DoctorRequestValidator()
    {
        RuleFor(x => x.Nombre).NotEmpty().MaximumLength(150);
        RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(200);
        RuleFor(x => x.Telefono).MaximumLength(40);
        RuleFor(x => x.Matricula).MaximumLength(60);
        RuleFor(x => x.Password)
            .MinimumLength(8)
            .MaximumLength(100)
            .Matches("[A-Z]").When(x => !string.IsNullOrEmpty(x.Password))
            .WithMessage("La contraseña debe incluir al menos una mayúscula.")
            .Matches("[a-z]").When(x => !string.IsNullOrEmpty(x.Password))
            .WithMessage("La contraseña debe incluir al menos una minúscula.")
            .Matches("[0-9]").When(x => !string.IsNullOrEmpty(x.Password))
            .WithMessage("La contraseña debe incluir al menos un número.");
    }
}

public sealed class PacienteRequestValidator : AbstractValidator<PacienteRequest>
{
    public PacienteRequestValidator()
    {
        RuleFor(x => x.Nombre).NotEmpty().MaximumLength(150);
        RuleFor(x => x.Apellidos).MaximumLength(150);
        RuleFor(x => x.Telefono).MaximumLength(40);
        RuleFor(x => x.Email).EmailAddress().MaximumLength(200).When(x => !string.IsNullOrWhiteSpace(x.Email));
        RuleFor(x => x.ObraSocial).MaximumLength(120);
        RuleFor(x => x.Alergias).MaximumLength(1000);
        RuleFor(x => x.Notas).MaximumLength(2000);
        RuleFor(x => x.FechaNacimiento).LessThan(DateTime.Today).When(x => x.FechaNacimiento is not null);
    }
}
