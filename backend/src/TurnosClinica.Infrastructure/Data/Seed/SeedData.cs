using Microsoft.Extensions.Logging;
using TurnosClinica.Domain.Entities;
using TurnosClinica.Domain.Enums;

namespace TurnosClinica.Infrastructure.Data.Seed;

public static class SeedData
{
    public static async Task EjecutarAsync(
        ClinicaDbContext db,
        SemillaOpciones opciones,
        ILogger logger,
        CancellationToken ct = default)
    {
        if (db.Usuarios.Any())
        {
            logger.LogInformation("La base ya contiene datos; no se ejecuta la semilla.");
            return;
        }

        var ahora = DateTime.UtcNow;
        var hoy = DateTime.Today;

        var especialidades = new List<Especialidad>
        {
            new() { Nombre = "Medicina General", Descripcion = "Atención primaria y control general." },
            new() { Nombre = "Cardiología", Descripcion = "Diagnóstico y seguimiento cardiovascular." },
            new() { Nombre = "Dermatología", Descripcion = "Enfermedades de la piel, cabello y uñas." },
            new() { Nombre = "Pediatría", Descripcion = "Atención integral de niños y adolescentes." },
            new() { Nombre = "Ginecología", Descripcion = "Salud integral de la mujer." }
        };

        var consultorios = new List<Consultorio>
        {
            new() { Nombre = "Consultorio 1", Piso = "Planta baja" },
            new() { Nombre = "Consultorio 2", Piso = "Planta baja" },
            new() { Nombre = "Consultorio 3", Piso = "Piso 1" },
            new() { Nombre = "Consultorio 4", Piso = "Piso 1" }
        };

        var servicios = new List<Servicio>
        {
            new() { Nombre = "Consulta general", Descripcion = "Consulta médica de 30 minutos.", Especialidad = especialidades[0], DuracionMin = 30, Precio = 25m },
            new() { Nombre = "Control y seguimiento", Descripcion = "Revisión de evolución de 20 minutos.", Especialidad = especialidades[0], DuracionMin = 20, Precio = 18m },
            new() { Nombre = "Consulta cardiológica", Descripcion = "Evaluación cardiovascular completa.", Especialidad = especialidades[1], DuracionMin = 45, Precio = 40m },
            new() { Nombre = "Consulta dermatológica", Descripcion = "Evaluación de piel y anexos.", Especialidad = especialidades[2], DuracionMin = 30, Precio = 35m },
            new() { Nombre = "Control pediátrico", Descripcion = "Control de crecimiento y desarrollo.", Especialidad = especialidades[3], DuracionMin = 30, Precio = 30m },
            new() { Nombre = "Procedimiento menor", Descripcion = "Procedimiento ambulatorio sencillo.", Especialidad = especialidades[2], DuracionMin = 45, Precio = 60m },
            new() { Nombre = "Teleconsulta", Descripcion = "Atención remota de 20 minutos.", Especialidad = especialidades[0], DuracionMin = 20, Precio = 15m }
        };

        var admin = new User
        {
            Nombre = "Administrador General",
            Email = "admin@clinica.com",
            Telefono = "+54 11 4000-0001",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(opciones.ClaveAdmin, workFactor: 11),
            Rol = Rol.ADMIN
        };

        var recepcion = new User
        {
            Nombre = "Valentina Recepción",
            Email = "recepcion@clinica.com",
            Telefono = "+54 11 4000-0002",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(opciones.ClaveRecepcion, workFactor: 11),
            Rol = Rol.RECEPCION
        };

        var doctores = new List<Doctor>
        {
            new()
            {
                User = new User
                {
                    Nombre = "Dra. Laura Méndez",
                    Email = "laura.mendez@clinica.com",
                    Telefono = "+54 11 4000-0101",
                    PasswordHash = BCrypt.Net.BCrypt.HashPassword(opciones.ClaveDoctor, workFactor: 11),
                    Rol = Rol.DOCTOR
                },
                Especialidad = especialidades[0],
                Matricula = "MP-10231"
            },
            new()
            {
                User = new User
                {
                    Nombre = "Dr. Martín Salas",
                    Email = "martin.salas@clinica.com",
                    Telefono = "+54 11 4000-0102",
                    PasswordHash = BCrypt.Net.BCrypt.HashPassword(opciones.ClaveDoctor, workFactor: 11),
                    Rol = Rol.DOCTOR
                },
                Especialidad = especialidades[1],
                Matricula = "MP-10450"
            },
            new()
            {
                User = new User
                {
                    Nombre = "Dra. Paula Ríos",
                    Email = "paula.rios@clinica.com",
                    Telefono = "+54 11 4000-0103",
                    PasswordHash = BCrypt.Net.BCrypt.HashPassword(opciones.ClaveDoctor, workFactor: 11),
                    Rol = Rol.DOCTOR
                },
                Especialidad = especialidades[2],
                Matricula = "MP-10877"
            },
            new()
            {
                User = new User
                {
                    Nombre = "Dr. Ignacio Vidal",
                    Email = "ignacio.vidal@clinica.com",
                    Telefono = "+54 11 4000-0104",
                    PasswordHash = BCrypt.Net.BCrypt.HashPassword(opciones.ClaveDoctor, workFactor: 11),
                    Rol = Rol.DOCTOR
                },
                Especialidad = especialidades[3],
                Matricula = "MP-11002"
            }
        };

        var pacienteDemo = new Paciente
        {
            User = new User
            {
                Nombre = "Ana Pérez",
                Email = "paciente@clinica.com",
                Telefono = "+54 11 5555-1000",
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(opciones.ClavePaciente, workFactor: 11),
                Rol = Rol.PACIENTE
            },
            NumeroHistoria = "HC-000001",
            Nombre = "Ana",
            Apellidos = "Pérez",
            Email = "paciente@clinica.com",
            Telefono = "+54 11 5555-1000",
            FechaNacimiento = new DateTime(1991, 4, 18),
            Genero = Genero.FEMENINO,
            ObraSocial = "OSDE 310"
        };

        var pacientes = new List<Paciente>
        {
            pacienteDemo,
            new() { NumeroHistoria = "HC-000002", Nombre = "Luis", Apellidos = "Gómez", Telefono = "+54 11 5555-1001", Email = "luis.gomez@mail.com", FechaNacimiento = new DateTime(1985, 9, 2), Genero = Genero.MASCULINO, ObraSocial = "Swiss Medical" },
            new() { NumeroHistoria = "HC-000003", Nombre = "María", Apellidos = "Rodríguez", Telefono = "+54 11 5555-1002", Email = "maria.rodriguez@mail.com", FechaNacimiento = new DateTime(1978, 1, 25), Genero = Genero.FEMENINO, ObraSocial = "IOMA" },
            new() { NumeroHistoria = "HC-000004", Nombre = "Carlos", Apellidos = "Fernández", Telefono = "+54 11 5555-1003", FechaNacimiento = new DateTime(1969, 7, 14), Genero = Genero.MASCULINO, ObraSocial = "PAMI" },
            new() { NumeroHistoria = "HC-000005", Nombre = "Lucía", Apellidos = "Martínez", Telefono = "+54 11 5555-1004", FechaNacimiento = new DateTime(2001, 11, 30), Genero = Genero.FEMENINO, ObraSocial = "Medifé" },
            new() { NumeroHistoria = "HC-000006", Nombre = "Jorge", Apellidos = "Silva", Telefono = "+54 11 5555-1005", FechaNacimiento = new DateTime(1958, 3, 8), Genero = Genero.MASCULINO, ObraSocial = "PAMI" },
            new() { NumeroHistoria = "HC-000007", Nombre = "Sofía", Apellidos = "Torres", Telefono = "+54 11 5555-1006", FechaNacimiento = new DateTime(2015, 6, 21), Genero = Genero.FEMENINO, ObraSocial = "OSDE 210" },
            new() { NumeroHistoria = "HC-000008", Nombre = "Diego", Apellidos = "Ramírez", Telefono = "+54 11 5555-1007", FechaNacimiento = new DateTime(1996, 12, 5), Genero = Genero.MASCULINO }
        };

        var horarios = new List<Horario>();

        foreach (var doctor in doctores)
        {
            for (var dia = DiaSemana.LUNES; dia <= DiaSemana.VIERNES; dia++)
            {
                horarios.Add(new Horario
                {
                    Doctor = doctor,
                    DiaSemana = dia,
                    HoraInicio = new TimeSpan(8, 0, 0),
                    HoraFin = new TimeSpan(16, 0, 0),
                    IntervaloMin = 30
                });
            }
        }

        var ausencia = new Ausencia
        {
            Doctor = doctores[1],
            Desde = hoy.AddDays(2).AddHours(8),
            Hasta = hoy.AddDays(2).AddHours(13),
            Tipo = TipoAusencia.VACACIONES,
            Motivo = "Congreso de cardiología",
            Estado = EstadoAusencia.APROBADA,
            AprobadaPor = admin
        };

        db.Especialidades.AddRange(especialidades);
        db.Consultorios.AddRange(consultorios);
        db.Servicios.AddRange(servicios);
        db.Usuarios.Add(admin);
        db.Usuarios.Add(recepcion);
        db.Doctores.AddRange(doctores);
        db.Pacientes.AddRange(pacientes);
        db.Horarios.AddRange(horarios);
        db.Ausencias.Add(ausencia);

        var numeroTurno = 1;

        Turno CrearTurno(int diaOffset, int hora, int minuto, int doctor, int paciente, int servicio, EstadoTurno estado)
        {
            var inicio = hoy.AddDays(diaOffset).AddHours(hora).AddMinutes(minuto);
            var servicioElegido = servicios[servicio];

            return new Turno
            {
                Codigo = $"T-{hoy.Year}-{numeroTurno++.ToString().PadLeft(5, '0')}",
                Paciente = pacientes[paciente],
                Doctor = doctores[doctor],
                Servicio = servicioElegido,
                Consultorio = consultorios[doctor % consultorios.Count],
                FechaInicio = inicio,
                FechaFin = inicio.AddMinutes(servicioElegido.DuracionMin),
                Estado = estado,
                MotivoConsulta = "Consulta de control",
                CreadoPor = recepcion,
                ConfirmadaEn = estado is EstadoTurno.CONFIRMADA or EstadoTurno.EN_ATENCION or EstadoTurno.ATENDIDA ? ahora : null,
                FinalizadaEn = estado is EstadoTurno.ATENDIDA or EstadoTurno.NO_ASISTIO or EstadoTurno.CANCELADA ? ahora : null,
                MotivoCancelacion = estado == EstadoTurno.CANCELADA ? "Cancelado por el paciente" : null
            };
        }

        var turnos = new List<Turno>
        {
            CrearTurno(0, 9, 0, 0, 0, 0, EstadoTurno.CONFIRMADA),
            CrearTurno(0, 9, 30, 0, 1, 1, EstadoTurno.ATENDIDA),
            CrearTurno(0, 10, 0, 1, 2, 2, EstadoTurno.CONFIRMADA),
            CrearTurno(0, 11, 0, 2, 3, 3, EstadoTurno.EN_ATENCION),
            CrearTurno(0, 14, 0, 3, 6, 4, EstadoTurno.PENDIENTE),
            CrearTurno(1, 8, 30, 0, 4, 0, EstadoTurno.CONFIRMADA),
            CrearTurno(1, 9, 0, 1, 5, 2, EstadoTurno.PENDIENTE),
            CrearTurno(1, 10, 0, 2, 0, 5, EstadoTurno.CONFIRMADA),
            CrearTurno(1, 15, 0, 3, 1, 4, EstadoTurno.CANCELADA),
            CrearTurno(2, 8, 0, 0, 2, 1, EstadoTurno.PENDIENTE),
            CrearTurno(2, 10, 30, 2, 3, 3, EstadoTurno.CONFIRMADA),
            CrearTurno(2, 12, 0, 3, 4, 4, EstadoTurno.PENDIENTE),
            CrearTurno(3, 9, 0, 1, 5, 2, EstadoTurno.CONFIRMADA),
            CrearTurno(3, 11, 0, 0, 6, 0, EstadoTurno.PENDIENTE),
            CrearTurno(4, 8, 30, 2, 7, 6, EstadoTurno.CONFIRMADA),
            CrearTurno(4, 13, 0, 3, 0, 4, EstadoTurno.PENDIENTE),
            CrearTurno(-1, 9, 0, 0, 3, 0, EstadoTurno.ATENDIDA),
            CrearTurno(-1, 10, 0, 1, 4, 2, EstadoTurno.NO_ASISTIO),
            CrearTurno(-1, 11, 0, 2, 5, 3, EstadoTurno.ATENDIDA),
            CrearTurno(-2, 9, 30, 3, 6, 4, EstadoTurno.ATENDIDA)
        };

        db.Turnos.AddRange(turnos);

        db.Notificaciones.AddRange(
            new Notificacion
            {
                User = doctores[0].User,
                Turno = turnos[0],
                Tipo = TipoNotificacion.TURNO_CREADO,
                Titulo = "Nuevo turno asignado",
                Mensaje = $"Se asignó un turno a las {turnos[0].FechaInicio:HH:mm} del {turnos[0].FechaInicio:dd/MM}.",
                Leida = false
            },
            new Notificacion
            {
                User = doctores[1].User,
                Turno = turnos[2],
                Tipo = TipoNotificacion.TURNO_CONFIRMADO,
                Titulo = "Turno confirmado",
                Mensaje = "El paciente confirmó su asistencia.",
                Leida = false
            },
            new Notificacion
            {
                User = pacienteDemo.User,
                Turno = turnos[0],
                Tipo = TipoNotificacion.TURNO_CONFIRMADO,
                Titulo = "Tu turno está confirmado",
                Mensaje = $"Te esperamos el {turnos[0].FechaInicio:dd/MM} a las {turnos[0].FechaInicio:HH:mm}.",
                Leida = false
            },
            new Notificacion
            {
                User = admin,
                Tipo = TipoNotificacion.SISTEMA,
                Titulo = "Bienvenido al sistema",
                Mensaje = "La clínica quedó configurada con datos de demostración.",
                Leida = false
            });

        await db.SaveChangesAsync(ct);

        logger.LogInformation(
            "Semilla aplicada: {Doctores} doctores, {Pacientes} pacientes y {Turnos} turnos.",
            doctores.Count,
            pacientes.Count,
            turnos.Count);
    }
}
