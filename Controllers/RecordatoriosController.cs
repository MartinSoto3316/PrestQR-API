using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using PrestQR_API.Exceptions;
using PrestQR_API.Models;
using PrestQR_API.Models.DTOs;
using PrestQR_API.Services;

namespace PrestQR_API.Controllers
{
    /// <summary>
    /// Disparador diario de recordatorios (D-P5: cron-job.org). No usa JWT: el cron envía la clave
    /// configurada en Notificaciones:ClaveCron en el encabezado X-Clave-Cron.
    /// Se puede llamar varias veces al día sin duplicar avisos (índice único en la BD).
    /// </summary>
    [ApiController]
    [AllowAnonymous]
    [Route("api/recordatorios")]
    public class RecordatoriosController : ControllerBase
    {
        public const string EncabezadoClave = "X-Clave-Cron";

        private readonly INotificacionService _notificacionService;
        private readonly NotificacionesOpciones _opciones;

        public RecordatoriosController(INotificacionService notificacionService, IOptions<NotificacionesOpciones> opciones)
        {
            _notificacionService = notificacionService;
            _opciones = opciones.Value;
        }

        /// <summary>Envía el recordatorio de "vence mañana" y el aviso de "vencido" a los alumnos que correspondan.</summary>
        [HttpPost]
        public async Task<ActionResult<RecordatoriosResponse>> Enviar([FromHeader(Name = EncabezadoClave)] string? clave)
        {
            if (!ClaveValida(clave))
            {
                throw new NoAutorizadoException("La clave del cron no es válida.");
            }

            return Ok(await _notificacionService.EnviarRecordatoriosAsync());
        }

        // Comparación en tiempo constante para no revelar la clave por el tiempo de respuesta.
        private bool ClaveValida(string? clave)
        {
            if (string.IsNullOrEmpty(_opciones.ClaveCron) || string.IsNullOrEmpty(clave))
            {
                return false;
            }

            return CryptographicOperations.FixedTimeEquals(
                Encoding.UTF8.GetBytes(clave),
                Encoding.UTF8.GetBytes(_opciones.ClaveCron));
        }
    }
}
