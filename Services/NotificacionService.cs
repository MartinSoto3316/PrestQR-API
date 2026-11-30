using System.Globalization;
using System.Net;
using System.Text.Json;
using Lib.Net.Http.WebPush;
using Lib.Net.Http.WebPush.Authentication;
using Microsoft.Extensions.Options;
using PrestQR_API.Exceptions;
using PrestQR_API.Models;
using PrestQR_API.Models.DTOs;
using PrestQR_API.Models.Entities;
using PrestQR_API.Repositories;

namespace PrestQR_API.Services
{
    /// <summary>
    /// Cada aviso se guarda primero en la tabla notificaciones (historial del alumno) y después se envía
    /// por Web Push a todos sus celulares suscritos. Si el push falla, el historial ya quedó guardado.
    /// </summary>
    public class NotificacionService : INotificacionService, IDisposable
    {
        // Al tocar la notificación, la PWA abre esta pantalla (enrutamiento por hash).
        private const string UrlMisPrestamos = "/#/mis-prestamos";
        private const int LimiteHistorial = 50;

        // Solo se envía a los servicios push reales. Evita que alguien registre una URL interna
        // y use la API para hacer peticiones a otros servidores (SSRF).
        private static readonly string[] ServiciosPushPermitidos =
        [
            "fcm.googleapis.com",          // Chrome, Edge y navegadores Android
            ".push.apple.com",             // Safari en iPhone y Mac
            ".push.services.mozilla.com",  // Firefox
            ".notify.windows.com"          // Edge antiguo en Windows
        ];

        private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

        private readonly INotificacionRepository _notificaciones;
        private readonly IPrestamoRepository _prestamos;
        private readonly PushServiceClient _push;
        private readonly NotificacionesOpciones _opciones;
        private readonly ILogger<NotificacionService> _logger;
        private readonly VapidAuthentication? _vapid;

        public NotificacionService(
            INotificacionRepository notificaciones,
            IPrestamoRepository prestamos,
            PushServiceClient push,
            IOptions<NotificacionesOpciones> opciones,
            ILogger<NotificacionService> logger)
        {
            _notificaciones = notificaciones;
            _prestamos = prestamos;
            _push = push;
            _opciones = opciones.Value;
            _logger = logger;

            // Las claves ya se validaron al arrancar (Program.cs).
            if (_opciones.PushConfigurado)
            {
                _vapid = new VapidAuthentication(_opciones.VapidClavePublica, _opciones.VapidClavePrivada)
                {
                    Subject = _opciones.VapidAsunto
                };
            }
        }

        // ---------- Avisos automáticos ----------

        public Task AvisarPrestamoRegistradoAsync(Prestamo p) => NotificarAsync(
            p.AlumnoId, p.Id, TiposNotificacion.Registrado,
            "Préstamo registrado",
            $"Te prestaron {Equipo(p)}. Devuélvelo a más tardar el {Fecha(p.FechaLimite)}.");

        public Task AvisarDevolucionAsync(Prestamo p) => NotificarAsync(
            p.AlumnoId, p.Id, TiposNotificacion.Devuelto,
            "Devolución registrada",
            $"Se registró la devolución de {Equipo(p)}. ¡Gracias!");

        public async Task<RecordatoriosResponse> EnviarRecordatoriosAsync()
        {
            var hoy = await _notificaciones.ObtenerHoyHermosilloAsync();
            var manana = hoy.AddDays(1);
            var activos = await _prestamos.ListarAsync(new PrestamoFiltro { Estado = EstadosPrestamo.Activo });
            var resultado = new RecordatoriosResponse();

            foreach (var p in activos)
            {
                if (p.FechaLimite == manana)
                {
                    if (await NotificarAsync(p.AlumnoId, p.Id, TiposNotificacion.Recordatorio,
                            "Tu préstamo vence mañana",
                            $"Devuelve {Equipo(p)} a más tardar mañana, {Fecha(p.FechaLimite)}."))
                    {
                        resultado.Recordatorios++;
                    }
                }
                else if (p.FechaLimite < hoy)
                {
                    if (await NotificarAsync(p.AlumnoId, p.Id, TiposNotificacion.Vencido,
                            "Préstamo vencido",
                            $"El plazo para devolver {Equipo(p)} venció el {Fecha(p.FechaLimite)}. Devuélvelo lo antes posible."))
                    {
                        resultado.Vencidos++;
                    }
                }
            }

            _logger.LogInformation("Recordatorios enviados: {Recordatorios} por vencer, {Vencidos} vencidos",
                resultado.Recordatorios, resultado.Vencidos);
            return resultado;
        }

        // ---------- Pantalla del alumno ----------

        public Task<IEnumerable<Notificacion>> ListarAsync(int alumnoId) =>
            _notificaciones.ListarAsync(alumnoId, LimiteHistorial);

        public Task MarcarLeidasAsync(int alumnoId) => _notificaciones.MarcarLeidasAsync(alumnoId);

        public ClavePublicaResponse ObtenerClavePublica() => new()
        {
            ClavePublica = _opciones.PushConfigurado ? _opciones.VapidClavePublica : null
        };

        public async Task SuscribirAsync(int alumnoId, SuscripcionRequest request)
        {
            if (!_opciones.PushConfigurado)
            {
                throw new ReglaNegocioException("Las notificaciones push no están configuradas en el servidor.");
            }
            if (!EsServicioPushPermitido(request.Endpoint))
            {
                throw new ValidacionException("La suscripción no pertenece a un servicio de notificaciones conocido.");
            }

            await _notificaciones.GuardarSuscripcionAsync(
                alumnoId, request.Endpoint.Trim(), request.Keys.P256dh.Trim(), request.Keys.Auth.Trim());
        }

        public Task CancelarSuscripcionAsync(int alumnoId, string endpoint) =>
            _notificaciones.EliminarSuscripcionAsync(alumnoId, endpoint.Trim());

        // ---------- Envío ----------

        /// <summary>
        /// Guarda el aviso y lo envía a los celulares del alumno.
        /// Devuelve false si ese aviso ya existía (no se repite). Nunca lanza excepción.
        /// </summary>
        private async Task<bool> NotificarAsync(int alumnoId, int prestamoId, string tipo, string titulo, string cuerpo)
        {
            try
            {
                if (await _notificaciones.CrearAsync(alumnoId, prestamoId, tipo, titulo, cuerpo) is null)
                {
                    return false;
                }

                if (_vapid is not null)
                {
                    await EnviarPushAsync(alumnoId, titulo, cuerpo);
                }
                return true;
            }
            catch (Exception e)
            {
                _logger.LogError(e, "No se pudo generar la notificación {Tipo} del préstamo {PrestamoId}", tipo, prestamoId);
                return false;
            }
        }

        private async Task EnviarPushAsync(int alumnoId, string titulo, string cuerpo)
        {
            // Mismo formato que espera el service worker de la PWA (src/sw.js).
            var contenido = JsonSerializer.Serialize(new { titulo, cuerpo, url = UrlMisPrestamos }, Json);

            foreach (var suscripcion in await _notificaciones.ListarSuscripcionesAsync(alumnoId))
            {
                var destino = new PushSubscription { Endpoint = suscripcion.Endpoint };
                destino.SetKey(PushEncryptionKeyName.P256DH, suscripcion.P256dh);
                destino.SetKey(PushEncryptionKeyName.Auth, suscripcion.Auth);

                var mensaje = new PushMessage(contenido)
                {
                    TimeToLive = 60 * 60 * 24, // si el celular está apagado, el aviso espera hasta 1 día
                    Urgency = PushMessageUrgency.Normal
                };

                using var tiempoLimite = new CancellationTokenSource(TimeSpan.FromSeconds(10));
                try
                {
                    await _push.RequestPushMessageDeliveryAsync(destino, mensaje, _vapid, tiempoLimite.Token);
                }
                catch (PushServiceClientException e) when (e.StatusCode is HttpStatusCode.NotFound or HttpStatusCode.Gone)
                {
                    // El alumno desinstaló la app o quitó el permiso: la suscripción ya no sirve.
                    await _notificaciones.EliminarSuscripcionPorEndpointAsync(suscripcion.Endpoint);
                }
                catch (Exception e)
                {
                    _logger.LogWarning(e, "No se pudo enviar el push a la suscripción {SuscripcionId}", suscripcion.Id);
                }
            }
        }

        private static bool EsServicioPushPermitido(string endpoint) =>
            Uri.TryCreate(endpoint.Trim(), UriKind.Absolute, out var uri)
            && uri.Scheme == Uri.UriSchemeHttps
            && ServiciosPushPermitidos.Any(host => host.StartsWith('.')
                ? uri.Host.EndsWith(host, StringComparison.OrdinalIgnoreCase)
                : uri.Host.Equals(host, StringComparison.OrdinalIgnoreCase));

        private static string Equipo(Prestamo p) => $"{p.EquipoNombre} ({p.EquipoCodigoQr})";
        private static string Fecha(DateOnly fecha) => fecha.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);

        public void Dispose() => _vapid?.Dispose();
    }
}
