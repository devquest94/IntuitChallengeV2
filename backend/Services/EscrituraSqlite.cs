using ConsultasPlan.Data;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace ConsultasPlan.Services;

public sealed class EscrituraSqlite(AppDbContext db)
{
    public async Task<T> EjecutarAsync<T>(Func<Task<T>> operacion, CancellationToken ct)
    {
        await db.Database.OpenConnectionAsync(ct);
        try
        {
            ct.ThrowIfCancellationRequested();
            var conexion = (SqliteConnection)db.Database.GetDbConnection();
            // BEGIN IMMEDIATE toma el turno de escritura antes de leer el cupo o el estado.
            using var transaccion = conexion.BeginTransaction(deferred: false);
            await using var transaccionEf = (await db.Database.UseTransactionAsync(transaccion, ct))!;
            var resultado = await operacion();
            await transaccionEf.CommitAsync(ct);
            return resultado;
        }
        finally
        {
            await db.Database.CloseConnectionAsync();
        }
    }
}
