// Datos/CatalogoSqlServer.cs · OTRO adaptador del mismo puerto: lee la base Musa real.
using Microsoft.Data.SqlClient; // SqlConnection, SqlCommand, SqlDataReader (llega con el paquete NuGet)
using Musa.Demo.Dominio;

namespace Musa.Demo.Datos;

/// <summary>
/// La misma membrana (ILectorCatalogo), pero leyendo la base Musa real.
/// Solo SELECT: el demo nunca inserta, actualiza ni borra.
/// Se activa con la variable de entorno MUSA_CONN.
/// </summary>
// Todavía no dice ": ILectorCatalogo": no podría cumplirlo hasta tener los 7 catálogos (paso 19).
public sealed class CatalogoSqlServer(string cadenaConexion)
{
    public string Origen => "SQL Server (base Musa, solo lectura)";

    // Cada catálogo = una consulta + cómo convertir una fila en un record. r.GetInt32(0): la columna 0 como int.
    public Task<IReadOnlyList<Pais>> PaisesAsync(CancellationToken ct = default) => Leer(
        "SELECT PaisID, CodigoPais, NombrePais, Continente FROM Paises",
        r => new Pais(r.GetInt32(0), r.GetString(1), r.GetString(2), r.GetString(3)), ct);

    // Func<SqlDataReader, T> mapear: una FUNCIÓN como parámetro. Quien llama dice cómo se arma cada fila.
    private async Task<IReadOnlyList<T>> Leer<T>(string sql, Func<SqlDataReader, T> mapear, CancellationToken ct)
    {
        // await using: al salir del método se cierra la conexión, aunque haya una excepción.
        // Abrir y cerrar en cada lectura es barato: SqlClient reutiliza conexiones (pool).
        await using var conexion = new SqlConnection(cadenaConexion);
        await conexion.OpenAsync(ct);
        await using var comando = new SqlCommand(sql, conexion);
        await using var lector = await comando.ExecuteReaderAsync(ct);

        var filas = new List<T>();
        while (await lector.ReadAsync(ct)) // ReadAsync avanza a la fila siguiente; false cuando no hay más
            filas.Add(mapear(lector));
        return filas;
    }
}
