using PrestQR_API.Models.DTOs;
using PrestQR_API.Models.Entities;

namespace PrestQR_API.Services
{
    public interface IFotoService
    {
        Task<Foto> ObtenerEquipoAsync(int equipoId, bool miniatura);
        Task<FotoGuardadaResponse> GuardarEquipoAsync(int equipoId, SubirFotoRequest request);
        Task EliminarEquipoAsync(int equipoId);

        /// <summary>Foto de perfil de un alumno, administrada por el admin (por id de alumno).</summary>
        Task<Foto> ObtenerAlumnoAsync(int alumnoId, bool miniatura);
        Task<FotoGuardadaResponse> GuardarAlumnoAsync(int alumnoId, SubirFotoRequest request);
        Task EliminarAlumnoAsync(int alumnoId);

        /// <summary>Foto de perfil propia del usuario que inició sesión (admin o alumno).</summary>
        Task<Foto> ObtenerUsuarioAsync(int usuarioId, bool miniatura);
        Task<FotoGuardadaResponse> GuardarUsuarioAsync(int usuarioId, SubirFotoRequest request);
        Task EliminarUsuarioAsync(int usuarioId);
    }
}
