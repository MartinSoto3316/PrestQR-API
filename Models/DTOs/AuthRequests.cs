using System.ComponentModel.DataAnnotations;

namespace PrestQR_API.Models.DTOs
{
    public class LoginRequest
    {
        [Required(ErrorMessage = "El email es obligatorio.")]
        [EmailAddress(ErrorMessage = "El email no es válido.")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "La contraseña es obligatoria.")]
        [StringLength(100, ErrorMessage = "La contraseña no puede tener más de 100 caracteres.")]
        public string Password { get; set; } = string.Empty;
    }

    /// <summary>
    /// Datos del usuario que inició sesión. La PWA usa el rol para decidir qué pantallas mostrar.
    /// </summary>
    public class UsuarioSesion
    {
        public int UsuarioId { get; set; }
        public string Email { get; set; } = string.Empty;
        public string Rol { get; set; } = string.Empty;

        /// <summary>Nombre del alumno o del administrador (usuarios.nombre).</summary>
        public string Nombre { get; set; } = string.Empty;

        /// <summary>Fecha de la foto de perfil (GET /api/auth/foto?v=...); null si no tiene foto.</summary>
        public DateTime? FotoActualizadaEn { get; set; }

        /// <summary>Solo viene cuando el rol es alumno.</summary>
        public int? AlumnoId { get; set; }
    }

    /// <summary>El usuario (admin o alumno) cambia su propia contraseña desde su perfil.</summary>
    public class CambiarPasswordRequest
    {
        [Required(ErrorMessage = "La contraseña actual es obligatoria.")]
        [StringLength(100, ErrorMessage = "La contraseña no puede tener más de 100 caracteres.")]
        public string PasswordActual { get; set; } = string.Empty;

        [Required(ErrorMessage = "La contraseña nueva es obligatoria.")]
        [StringLength(100, MinimumLength = 8, ErrorMessage = "La contraseña nueva debe tener al menos 8 caracteres.")]
        public string PasswordNueva { get; set; } = string.Empty;
    }

    public class LoginResponse
    {
        public string Token { get; set; } = string.Empty;
        public DateTime ExpiraEn { get; set; }
        public UsuarioSesion Usuario { get; set; } = null!;
    }
}
