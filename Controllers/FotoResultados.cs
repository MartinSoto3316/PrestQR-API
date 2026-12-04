using Microsoft.AspNetCore.Mvc;
using PrestQR_API.Models.Entities;

namespace PrestQR_API.Controllers
{
    public static class FotoResultados
    {
        /// <summary>
        /// Tamaño máximo de la petición al subir una foto: foto (1 MB) + miniatura (256 KB) + encabezados del multipart.
        /// Por encima de esto Kestrel responde 413 sin leer el archivo.
        /// </summary>
        public const long MaxBytesPeticion = 1_400_000;

        /// <summary>
        /// Devuelve los bytes de la foto. Cache-Control "private": solo la guarda el navegador de quien la pidió,
        /// nunca un proxy (las fotos de alumnos son datos personales). La PWA agrega ?v=fecha a la URL, así que
        /// al cambiar la foto la URL cambia y no se muestra la anterior.
        /// </summary>
        public static FileContentResult Imagen(this ControllerBase controlador, Foto foto)
        {
            controlador.Response.Headers.CacheControl = "private, max-age=86400";
            return controlador.File(foto.Contenido, foto.TipoMime, lastModified: foto.ActualizadaEn, entityTag: null);
        }
    }
}
