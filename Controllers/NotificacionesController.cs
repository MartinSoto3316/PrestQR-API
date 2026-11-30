using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PrestQR_API.Auth;
using PrestQR_API.Models.DTOs;
using PrestQR_API.Models.Entities;
using PrestQR_API.Services;

namespace PrestQR_API.Controllers
{
    /// <summary>
    /// Notificaciones del alumno que inició sesión. El alumno sale del token, nunca de la URL,
    /// así que no puede ver ni cambiar las notificaciones de otros.
    /// </summary>
    [ApiController]
    [Authorize(Roles = Roles.Alumno)]
    [Route("api/notificaciones")]
    public class NotificacionesController : ControllerBase
    {
        private readonly INotificacionService _notificacionService;

        public NotificacionesController(INotificacionService notificacionService)
        {
            _notificacionService = notificacionService;
        }

        /// <summary>Últimas 50 notificaciones, de la más reciente a la más antigua.</summary>
        [HttpGet]
        public async Task<ActionResult<IEnumerable<Notificacion>>> Listar()
        {
            if (User.ObtenerAlumnoId() is not int alumnoId) return Forbid();
            return Ok(await _notificacionService.ListarAsync(alumnoId));
        }

        /// <summary>Marca todas como leídas (al abrir la pantalla de notificaciones).</summary>
        [HttpPatch("leidas")]
        public async Task<IActionResult> MarcarLeidas()
        {
            if (User.ObtenerAlumnoId() is not int alumnoId) return Forbid();
            await _notificacionService.MarcarLeidasAsync(alumnoId);
            return NoContent();
        }

        /// <summary>Clave pública VAPID para suscribir el celular. Es null si el servidor no tiene push configurado.</summary>
        [HttpGet("clave-publica")]
        public ActionResult<ClavePublicaResponse> ClavePublica()
        {
            return Ok(_notificacionService.ObtenerClavePublica());
        }

        /// <summary>Registra este celular para recibir notificaciones push.</summary>
        [HttpPost("suscripcion")]
        public async Task<IActionResult> Suscribir(SuscripcionRequest request)
        {
            if (User.ObtenerAlumnoId() is not int alumnoId) return Forbid();
            await _notificacionService.SuscribirAsync(alumnoId, request);
            return NoContent();
        }

        /// <summary>Deja de enviar notificaciones a este celular (al desactivarlas o cerrar sesión).</summary>
        [HttpDelete("suscripcion")]
        public async Task<IActionResult> CancelarSuscripcion([FromBody] EliminarSuscripcionRequest request)
        {
            if (User.ObtenerAlumnoId() is not int alumnoId) return Forbid();
            await _notificacionService.CancelarSuscripcionAsync(alumnoId, request.Endpoint);
            return NoContent();
        }
    }
}
