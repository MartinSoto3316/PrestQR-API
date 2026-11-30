namespace PrestQR_API.Models.Entities
{
    /// <summary>Aviso enviado a un alumno. Se guarda aunque el push no llegue (celular apagado, sin permiso).</summary>
    public class Notificacion
    {
        public int Id { get; set; }
        public int? PrestamoId { get; set; }
        public string Tipo { get; set; } = string.Empty;
        public string Titulo { get; set; } = string.Empty;
        public string Cuerpo { get; set; } = string.Empty;
        public bool Leida { get; set; }
        public DateTime CreadaEn { get; set; }
    }

    /// <summary>Celular (navegador) donde el alumno activó las notificaciones push.</summary>
    public class SuscripcionPush
    {
        public int Id { get; set; }
        public int AlumnoId { get; set; }
        public string Endpoint { get; set; } = string.Empty;
        public string P256dh { get; set; } = string.Empty;
        public string Auth { get; set; } = string.Empty;
    }

    public static class TiposNotificacion
    {
        public const string Registrado = "registrado";
        public const string Recordatorio = "recordatorio";
        public const string Vencido = "vencido";
        public const string Devuelto = "devuelto";
    }
}
