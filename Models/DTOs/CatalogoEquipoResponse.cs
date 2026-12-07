using PrestQR_API.Models.Entities;

namespace PrestQR_API.Models.DTOs
{
    /// <summary>
    /// Equipo tal como lo ve el alumno en el catálogo. No incluye el código QR
    /// (es lo que identifica al equipo al prestarlo) ni datos internos como la fecha de alta.
    /// </summary>
    public class CatalogoEquipoResponse
    {
        public int Id { get; set; }
        public string Nombre { get; set; } = string.Empty;
        public string? Modelo { get; set; }
        public string Estado { get; set; } = string.Empty;

        /// <summary>Versión de la foto para la URL; null si no tiene foto.</summary>
        public DateTime? FotoActualizadaEn { get; set; }

        public static CatalogoEquipoResponse Desde(Equipo e) => new()
        {
            Id = e.Id,
            Nombre = e.Nombre,
            Modelo = e.Modelo,
            Estado = e.Estado,
            FotoActualizadaEn = e.FotoActualizadaEn,
        };
    }
}
