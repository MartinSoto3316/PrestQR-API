using System.ComponentModel.DataAnnotations;

namespace PrestQR_API.Models.DTOs
{
    /// <summary>
    /// La fecha de préstamo no se envía: la pone la base de datos con la fecha y hora actuales.
    /// </summary>
    public class CrearPrestamoRequest
    {
        [Required(ErrorMessage = "El equipo es obligatorio.")]
        public int? EquipoId { get; set; }

        [Required(ErrorMessage = "El alumno es obligatorio.")]
        public int? AlumnoId { get; set; }

        /// <summary>Formato yyyy-MM-dd, por ejemplo 2026-11-05.</summary>
        [Required(ErrorMessage = "La fecha límite de devolución es obligatoria.")]
        public DateOnly? FechaLimite { get; set; }

        [StringLength(500)]
        public string? Observaciones { get; set; }
    }

    /// <summary>
    /// Cuerpo opcional de POST /api/prestamos/{id}/devolucion.
    /// Sin cuerpo (o sin fecha), la devolución queda con la fecha y hora del servidor.
    /// La app manda FechaDevolucion cuando la devolución se registró sin conexión y se envía después:
    /// así queda la hora en que el equipo se entregó de verdad, no la hora en que volvió la red.
    /// </summary>
    public class RegistrarDevolucionRequest
    {
        /// <summary>ISO 8601 con zona, por ejemplo 2026-12-08T17:30:00Z.</summary>
        public DateTimeOffset? FechaDevolucion { get; set; }
    }

    /// <summary>Filtros de GET /api/prestamos. Todos son opcionales.</summary>
    public class PrestamoFiltro
    {
        /// <summary>activo | completado</summary>
        public string? Estado { get; set; }

        /// <summary>true → solo préstamos activos con la fecha límite vencida.</summary>
        public bool Vencidos { get; set; }

        public int? EquipoId { get; set; }
        public int? AlumnoId { get; set; }
    }
}
