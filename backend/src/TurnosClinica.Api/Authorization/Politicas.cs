namespace TurnosClinica.Api.Authorization;

public static class Politicas
{
    public const string Admin = "SoloAdmin";

    public const string Staff = "Staff";

    public const string Clinica = "PersonalClinica";

    public const string Agenda = "GestionAgenda";
}
