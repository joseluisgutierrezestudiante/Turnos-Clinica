using TurnosClinica.Api.Dtos.Auth;
using TurnosClinica.Api.Dtos.Personas;
using TurnosClinica.Api.Validators;
using TurnosClinica.Domain.Enums;

namespace TurnosClinica.Tests.Api;

public class ValidadoresTests
{
    [Fact]
    public void LoginRequestValidator_PeticionValida_EsValida()
    {
        var resultado = new LoginRequestValidator().Validate(new LoginRequest("ana@test.com", "secreta"));

        Assert.True(resultado.IsValid);
    }

    [Theory]
    [InlineData("no-es-email", "secreta")]
    [InlineData("ana@test.com", "")]
    [InlineData("", "secreta")]
    public void LoginRequestValidator_DatosInvalidos_Falla(string email, string password)
    {
        var resultado = new LoginRequestValidator().Validate(new LoginRequest(email, password));

        Assert.False(resultado.IsValid);
    }

    [Fact]
    public void RegistroPacienteRequestValidator_PasswordFuerte_EsValida()
    {
        var resultado = new RegistroPacienteRequestValidator().Validate(Registro("Secreta123"));

        Assert.True(resultado.IsValid);
    }

    [Theory]
    [InlineData("sinmayuscula1")]
    [InlineData("SINMINUSCULA1")]
    [InlineData("SinNumero")]
    [InlineData("Ab1")]
    public void RegistroPacienteRequestValidator_PasswordDebil_Falla(string password)
    {
        var resultado = new RegistroPacienteRequestValidator().Validate(Registro(password));

        Assert.False(resultado.IsValid);
        Assert.Contains(resultado.Errors, e => e.PropertyName == nameof(RegistroPacienteRequest.Password));
    }

    [Fact]
    public void RegistroPacienteRequestValidator_FechaNacimientoFutura_Falla()
    {
        var resultado = new RegistroPacienteRequestValidator()
            .Validate(Registro("Secreta123", DateTime.Today.AddDays(1)));

        Assert.False(resultado.IsValid);
        Assert.Contains(resultado.Errors, e => e.PropertyName == nameof(RegistroPacienteRequest.FechaNacimiento));
    }

    [Fact]
    public void UsuarioRequestValidator_RolDoctor_Falla()
    {
        var resultado = new UsuarioRequestValidator()
            .Validate(new UsuarioRequest("Ana", "ana@test.com", null, Rol.DOCTOR, "Secreta123"));

        Assert.False(resultado.IsValid);
        Assert.Contains(resultado.Errors, e => e.PropertyName == nameof(UsuarioRequest.Rol));
    }

    [Fact]
    public void UsuarioRequestValidator_RolAdmin_EsValido()
    {
        var resultado = new UsuarioRequestValidator()
            .Validate(new UsuarioRequest("Ana", "ana@test.com", null, Rol.ADMIN, "Secreta123"));

        Assert.True(resultado.IsValid);
    }

    [Fact]
    public void DoctorRequestValidator_SinPassword_EsValido()
    {
        var resultado = new DoctorRequestValidator()
            .Validate(new DoctorRequest("Ana", "ana@test.com", null, null, null, null));

        Assert.True(resultado.IsValid);
    }

    [Fact]
    public void DoctorRequestValidator_PasswordDebil_Falla()
    {
        var resultado = new DoctorRequestValidator()
            .Validate(new DoctorRequest("Ana", "ana@test.com", null, null, null, "debil"));

        Assert.False(resultado.IsValid);
        Assert.Contains(resultado.Errors, e => e.PropertyName == nameof(DoctorRequest.Password));
    }

    [Fact]
    public void PacienteRequestValidator_EmailOpcionalVacio_EsValido()
    {
        var resultado = new PacienteRequestValidator().Validate(Paciente(null));

        Assert.True(resultado.IsValid);
    }

    [Fact]
    public void PacienteRequestValidator_EmailInvalido_Falla()
    {
        var resultado = new PacienteRequestValidator().Validate(Paciente("no-es-email"));

        Assert.False(resultado.IsValid);
        Assert.Contains(resultado.Errors, e => e.PropertyName == nameof(PacienteRequest.Email));
    }

    [Fact]
    public void PacienteRequestValidator_FechaNacimientoFutura_Falla()
    {
        var resultado = new PacienteRequestValidator()
            .Validate(Paciente(null) with { FechaNacimiento = DateTime.Today.AddDays(1) });

        Assert.False(resultado.IsValid);
        Assert.Contains(resultado.Errors, e => e.PropertyName == nameof(PacienteRequest.FechaNacimiento));
    }

    private static RegistroPacienteRequest Registro(string password, DateTime? fechaNacimiento = null) =>
        new("Ana", "Pérez", "ana@test.com", password, null, fechaNacimiento, null);

    private static PacienteRequest Paciente(string? email) =>
        new("Ana", null, null, Genero.NO_ESPECIFICADO, null, email, null, null, null);
}
