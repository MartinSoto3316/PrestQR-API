using PrestQR_API.Models.Entities;

namespace PrestQR_API.Repositories
{
    public interface IFotoRepository
    {
        /// <summary>Foto completa o miniatura; null si el dueño no tiene foto.</summary>
        Task<Foto?> ObtenerAsync(DestinoFoto destino, int duenoId, bool miniatura);

        /// <summary>Crea o reemplaza la foto y devuelve la fecha de actualización (sirve como versión para la caché).</summary>
        Task<DateTime> GuardarAsync(DestinoFoto destino, int duenoId, string tipoMime, byte[] contenido, byte[] miniatura);

        Task<bool> EliminarAsync(DestinoFoto destino, int duenoId);
    }
}
