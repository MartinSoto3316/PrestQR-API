namespace PrestQR_API.Models
{
    /// <summary>
    /// Sección "Notificaciones" de appsettings. Las claves NO van en appsettings.json:
    /// en desarrollo van en appsettings.Development.json y en el hosting en variables de entorno
    /// (Notificaciones__VapidClavePublica, Notificaciones__VapidClavePrivada, Notificaciones__ClaveCron).
    /// Las claves VAPID se generan una sola vez con: dotnet fsi scripts/generar-vapid.fsx
    /// </summary>
    public class NotificacionesOpciones
    {
        public const string Seccion = "Notificaciones";

        /// <summary>Clave pública VAPID (base64url). La PWA la usa para suscribir el celular.</summary>
        public string VapidClavePublica { get; set; } = string.Empty;

        /// <summary>Clave privada VAPID (base64url). Firma los envíos; nunca sale de la API.</summary>
        public string VapidClavePrivada { get; set; } = string.Empty;

        /// <summary>Contacto del responsable para los servicios push: "mailto:..." o una URL https.</summary>
        public string VapidAsunto { get; set; } = "https://prestqr.onrender.com";

        /// <summary>Clave que debe enviar el cron diario en el encabezado X-Clave-Cron.</summary>
        public string ClaveCron { get; set; } = string.Empty;

        /// <summary>Sin claves VAPID la API funciona igual: guarda el historial pero no envía push.</summary>
        public bool PushConfigurado =>
            !string.IsNullOrWhiteSpace(VapidClavePublica) && !string.IsNullOrWhiteSpace(VapidClavePrivada);
    }
}
