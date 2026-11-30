using PrestQR_API.Models.Entities;

namespace PrestQR_API.Repositories
{
    public interface INotificacionRepository
    {
        /// <summary>Devuelve null si ese aviso único (recordatorio o vencido) ya se había generado.</summary>
        Task<int?> CrearAsync(int alumnoId, int? prestamoId, string tipo, string titulo, string cuerpo);
        Task<IEnumerable<Notificacion>> ListarAsync(int alumnoId, int limite);
        Task MarcarLeidasAsync(int alumnoId);

        Task GuardarSuscripcionAsync(int alumnoId, string endpoint, string p256dh, string auth);
        Task EliminarSuscripcionAsync(int alumnoId, string endpoint);
        Task EliminarSuscripcionPorEndpointAsync(string endpoint);
        Task<IEnumerable<SuscripcionPush>> ListarSuscripcionesAsync(int alumnoId);

        Task<DateOnly> ObtenerHoyHermosilloAsync();
    }
}
