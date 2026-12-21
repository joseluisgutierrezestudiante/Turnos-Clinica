using FluentValidation;

namespace TurnosClinica.Api.Validators;

public sealed class LoginRequestValidator : AbstractValidator<Dtos.Auth.LoginRequest>
{
    public LoginRequestValidator()
    {
        RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(200);
        RuleFor(x => x.Password).NotEmpty().MaximumLength(100);
    }
}
