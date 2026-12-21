using Microsoft.EntityFrameworkCore;
using TurnosClinica.Infrastructure.Data;

namespace TurnosClinica.Api.Services;

internal static class NumeroHistoria
{
    public const int MaxIntentos = 3;

    public static async Task EjecutarAsync(
        ClinicaDbContext db,
        Func<int, CancellationToken, Task> intentar,
        CancellationToken ct)
    {
        for (var intento = 1; ; intento++)
        {
            var numero = await SiguienteAsync(db, ct);

            try
            {
                await intentar(numero, ct);
                return;
            }
            catch (DbUpdateException) when (intento < MaxIntentos)
            {
                db.ChangeTracker.Clear();
            }
        }
    }

    private static async Task<int> SiguienteAsync(ClinicaDbContext db, CancellationToken ct)
    {
        var numeros = await db.Pacientes
            .Where(p => p.NumeroHistoria.StartsWith("HC-"))
            .Select(p => p.NumeroHistoria)
            .ToListAsync(ct);

        var maxNumero = 0;

        foreach (var numero in numeros)
        {
            if (int.TryParse(numero.AsSpan(3), out var valor) && valor > maxNumero)
            {
                maxNumero = valor;
            }
        }

        var maxId = await db.Pacientes.Select(p => (int?)p.Id).MaxAsync(ct) ?? 0;

        return Math.Max(maxNumero, maxId) + 1;
    }
}
