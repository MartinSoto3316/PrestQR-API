using System.ComponentModel.DataAnnotations;

namespace PrestQR_API.Models.DTOs
{
    /// <summary>
    /// Foto enviada como multipart/form-data. La PWA ya la manda reducida y comprimida:
    /// "foto" (hasta 800 px por lado) y "miniatura" (hasta 160 px), en el mismo formato.
    /// </summary>
    public class SubirFotoRequest
    {
        [Required(ErrorMessage = "Falta la foto.")]
        public IFormFile Foto { get; set; } = null!;

        [Required(ErrorMessage = "Falta la miniatura de la foto.")]
        public IFormFile Miniatura { get; set; } = null!;
    }

    public class FotoGuardadaResponse
    {
        /// <summary>Fecha de la foto nueva. La PWA la agrega a la URL (?v=) para no mostrar la anterior desde la caché.</summary>
        public DateTime FotoActualizadaEn { get; set; }
    }
}
