using PrestQR_API.Models.DTOs;
using PrestQR_API.Models.Entities;

namespace PrestQR_API.Services
{
    public interface INotificacionService
    {
        // Avisos automáticos. Nunca lanzan excepción: si el push falla, el préstamo ya quedó registrado.
        Task AvisarPrestamoRegistradoAsync(Prestamo prestamo);
        Task AvisarDevolucionAsync(Prestamo prestamo);

        /// <summary>Lo llama el cron diario: recordatorio un día antes y aviso de vencido.</summary>
        Task<RecordatoriosResponse> EnviarRecordatoriosAsync();

        // Pantalla "Notificaciones" del alumno.
        Task<IEnumerable<Notificacion>> ListarAsync(int alumnoId);
        Task MarcarLeidasAsync(int alumnoId);

        ClavePublicaResponse ObtenerClavePublica();
        Task SuscribirAsync(int alumnoId, SuscripcionRequest request);
        Task CancelarSuscripcionAsync(int alumnoId, string endpoint);
    }
}
