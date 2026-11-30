using Dapper;
using Npgsql;
using PrestQR_API.Models.Entities;

namespace PrestQR_API.Repositories
{
    public class NotificacionRepository : INotificacionRepository
    {
        private readonly NpgsqlDataSource _dataSource;

        public NotificacionRepository(NpgsqlDataSource dataSource)
        {
            _dataSource = dataSource;
        }

        public async Task<int?> CrearAsync(int alumnoId, int? prestamoId, string tipo, string titulo, string cuerpo)
        {
            await using var conn = _dataSource.CreateConnection();
            // ON CONFLICT con el índice único parcial: si el cron corre dos veces, no se duplica el aviso.
            return await conn.ExecuteScalarAsync<int?>(
                """
                INSERT INTO public.notificaciones (alumno_id, prestamo_id, tipo, titulo, cuerpo)
                VALUES (@AlumnoId, @PrestamoId, @Tipo, @Titulo, @Cuerpo)
                ON CONFLICT (prestamo_id, tipo) WHERE tipo IN ('recordatorio', 'vencido') DO NOTHING
                RETURNING id
                """,
                new { AlumnoId = alumnoId, PrestamoId = prestamoId, Tipo = tipo, Titulo = titulo, Cuerpo = cuerpo });
        }

        public async Task<IEnumerable<Notificacion>> ListarAsync(int alumnoId, int limite)
        {
            await using var conn = _dataSource.CreateConnection();
            return await conn.QueryAsync<Notificacion>(
                """
                SELECT id, prestamo_id, tipo, titulo, cuerpo, leida, creada_en
                  FROM public.notificaciones
                 WHERE alumno_id = @AlumnoId
                 ORDER BY creada_en DESC, id DESC
                 LIMIT @Limite
                """,
                new { AlumnoId = alumnoId, Limite = limite });
        }

        public async Task MarcarLeidasAsync(int alumnoId)
        {
            await using var conn = _dataSource.CreateConnection();
            await conn.ExecuteAsync(
                "UPDATE public.notificaciones SET leida = true WHERE alumno_id = @AlumnoId AND leida = false",
                new { AlumnoId = alumnoId });
        }

        public async Task GuardarSuscripcionAsync(int alumnoId, string endpoint, string p256dh, string auth)
        {
            await using var conn = _dataSource.CreateConnection();
            // Si el celular ya estaba registrado (incluso con otro alumno que usó ese celular), se reasigna.
            await conn.ExecuteAsync(
                """
                INSERT INTO public.suscripciones_push (alumno_id, endpoint, p256dh, auth)
                VALUES (@AlumnoId, @Endpoint, @P256dh, @Auth)
                ON CONFLICT (endpoint) DO UPDATE
                   SET alumno_id = EXCLUDED.alumno_id,
                       p256dh    = EXCLUDED.p256dh,
                       auth      = EXCLUDED.auth,
                       creada_en = now()
                """,
                new { AlumnoId = alumnoId, Endpoint = endpoint, P256dh = p256dh, Auth = auth });
        }

        public async Task EliminarSuscripcionAsync(int alumnoId, string endpoint)
        {
            await using var conn = _dataSource.CreateConnection();
            await conn.ExecuteAsync(
                "DELETE FROM public.suscripciones_push WHERE alumno_id = @AlumnoId AND endpoint = @Endpoint",
                new { AlumnoId = alumnoId, Endpoint = endpoint });
        }

        public async Task EliminarSuscripcionPorEndpointAsync(string endpoint)
        {
            await using var conn = _dataSource.CreateConnection();
            await conn.ExecuteAsync(
                "DELETE FROM public.suscripciones_push WHERE endpoint = @Endpoint",
                new { Endpoint = endpoint });
        }

        public async Task<IEnumerable<SuscripcionPush>> ListarSuscripcionesAsync(int alumnoId)
        {
            await using var conn = _dataSource.CreateConnection();
            return await conn.QueryAsync<SuscripcionPush>(
                "SELECT id, alumno_id, endpoint, p256dh, auth FROM public.suscripciones_push WHERE alumno_id = @AlumnoId",
                new { AlumnoId = alumnoId });
        }

        public async Task<DateOnly> ObtenerHoyHermosilloAsync()
        {
            await using var conn = _dataSource.CreateConnection();
            var hoy = await conn.ExecuteScalarAsync<DateTime>("SELECT (now() AT TIME ZONE 'America/Hermosillo')::date");
            return DateOnly.FromDateTime(hoy);
        }
    }
}
