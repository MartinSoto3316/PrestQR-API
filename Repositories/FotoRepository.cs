using Dapper;
using Npgsql;
using PrestQR_API.Models.Entities;

namespace PrestQR_API.Repositories
{
    public class FotoRepository : IFotoRepository
    {
        private readonly NpgsqlDataSource _dataSource;

        public FotoRepository(NpgsqlDataSource dataSource)
        {
            _dataSource = dataSource;
        }

        // Los nombres de tabla y columna salen de este switch, nunca de la petición: no hay riesgo de inyección SQL.
        private static (string Tabla, string Columna) Tabla(DestinoFoto destino) => destino switch
        {
            DestinoFoto.Equipo => ("public.fotos_equipo", "equipo_id"),
            DestinoFoto.Usuario => ("public.fotos_usuario", "usuario_id"),
            _ => throw new ArgumentOutOfRangeException(nameof(destino))
        };

        public async Task<Foto?> ObtenerAsync(DestinoFoto destino, int duenoId, bool miniatura)
        {
            var (tabla, columna) = Tabla(destino);
            var bytes = miniatura ? "miniatura" : "contenido";

            await using var conn = _dataSource.CreateConnection();
            return await conn.QuerySingleOrDefaultAsync<Foto>(
                $"SELECT tipo_mime, {bytes} AS contenido, actualizada_en FROM {tabla} WHERE {columna} = @Id",
                new { Id = duenoId });
        }

        public async Task<DateTime> GuardarAsync(DestinoFoto destino, int duenoId, string tipoMime, byte[] contenido, byte[] miniatura)
        {
            var (tabla, columna) = Tabla(destino);

            await using var conn = _dataSource.CreateConnection();
            return await conn.ExecuteScalarAsync<DateTime>(
                $"""
                INSERT INTO {tabla} ({columna}, tipo_mime, contenido, miniatura, actualizada_en)
                VALUES (@Id, @TipoMime, @Contenido, @Miniatura, now())
                ON CONFLICT ({columna}) DO UPDATE
                   SET tipo_mime      = EXCLUDED.tipo_mime,
                       contenido      = EXCLUDED.contenido,
                       miniatura      = EXCLUDED.miniatura,
                       actualizada_en = EXCLUDED.actualizada_en
                RETURNING actualizada_en
                """,
                new { Id = duenoId, TipoMime = tipoMime, Contenido = contenido, Miniatura = miniatura });
        }

        public async Task<bool> EliminarAsync(DestinoFoto destino, int duenoId)
        {
            var (tabla, columna) = Tabla(destino);

            await using var conn = _dataSource.CreateConnection();
            var filas = await conn.ExecuteAsync($"DELETE FROM {tabla} WHERE {columna} = @Id", new { Id = duenoId });
            return filas > 0;
        }
    }
}
