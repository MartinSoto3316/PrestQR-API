using System.ComponentModel.DataAnnotations;

namespace PrestQR_API.Models.DTOs
{
    /// <summary>
    /// Mismo formato que devuelve <c>PushSubscription.toJSON()</c> en el navegador:
    /// { "endpoint": "https://...", "keys": { "p256dh": "...", "auth": "..." } }
    /// </summary>
    public class SuscripcionRequest
    {
        [Required(ErrorMessage = "Falta el endpoint de la suscripción.")]
        [StringLength(1000)]
        public string Endpoint { get; set; } = string.Empty;

        [Required(ErrorMessage = "Faltan las claves de la suscripción.")]
        public ClavesSuscripcion Keys { get; set; } = new();
    }

    public class ClavesSuscripcion
    {
        [Required(ErrorMessage = "Falta la clave p256dh de la suscripción.")]
        [StringLength(200)]
        public string P256dh { get; set; } = string.Empty;

        [Required(ErrorMessage = "Falta la clave auth de la suscripción.")]
        [StringLength(100)]
        public string Auth { get; set; } = string.Empty;
    }

    public class EliminarSuscripcionRequest
    {
        [Required(ErrorMessage = "Falta el endpoint de la suscripción.")]
        [StringLength(1000)]
        public string Endpoint { get; set; } = string.Empty;
    }

    /// <summary>ClavePublica es null si la API no tiene configuradas las claves VAPID.</summary>
    public class ClavePublicaResponse
    {
        public string? ClavePublica { get; set; }
    }

    /// <summary>Cuántos avisos nuevos se generaron en la ejecución del cron.</summary>
    public class RecordatoriosResponse
    {
        public int Recordatorios { get; set; }
        public int Vencidos { get; set; }
    }
}
