using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PrestQR_API.Auth;
using PrestQR_API.Models.DTOs;
using PrestQR_API.Services;

namespace PrestQR_API.Controllers
{
    /// <summary>
    /// Inicio de sesión con JWT. No hay endpoint de logout:
    /// cerrar sesión es borrar el token guardado en la PWA.
    /// </summary>
    [ApiController]
    [Route("api/auth")]
    public class AuthController : ControllerBase
    {
        private readonly IAuthService _authService;
        private readonly IFotoService _fotoService;

        public AuthController(IAuthService authService, IFotoService fotoService)
        {
            _authService = authService;
            _fotoService = fotoService;
        }

        /// <summary>Valida email y contraseña y devuelve el token con los datos del usuario.</summary>
        [AllowAnonymous]
        [HttpPost("login")]
        public async Task<ActionResult<LoginResponse>> Login(LoginRequest request)
        {
            return Ok(await _authService.LoginAsync(request));
        }

        /// <summary>Usuario del token actual. La PWA lo usa al abrir para saber si la sesión sigue válida.</summary>
        [Authorize]
        [HttpGet("me")]
        public async Task<ActionResult<UsuarioSesion>> Me()
        {
            return Ok(await _authService.ObtenerSesionAsync(User.ObtenerUsuarioId()));
        }

        /// <summary>
        /// El usuario de la sesión (admin o alumno) cambia su propia contraseña.
        /// Pide la actual para que nadie la cambie con un celular que se quedó con la sesión abierta.
        /// El token actual sigue siendo válido.
        /// </summary>
        [Authorize]
        [HttpPatch("password")]
        public async Task<IActionResult> CambiarPassword(CambiarPasswordRequest request)
        {
            await _authService.CambiarPasswordAsync(User.ObtenerUsuarioId(), request);
            return NoContent();
        }

        /// <summary>Foto de perfil del usuario de la sesión (admin o alumno).</summary>
        [Authorize]
        [HttpGet("foto")]
        public async Task<IActionResult> ObtenerFoto([FromQuery] bool miniatura = false)
        {
            return this.Imagen(await _fotoService.ObtenerUsuarioAsync(User.ObtenerUsuarioId(), miniatura));
        }

        /// <summary>Crea o reemplaza la foto de perfil propia (multipart/form-data con "foto" y "miniatura").</summary>
        [Authorize]
        [HttpPut("foto")]
        [RequestSizeLimit(FotoResultados.MaxBytesPeticion)]
        public async Task<ActionResult<FotoGuardadaResponse>> GuardarFoto([FromForm] SubirFotoRequest request)
        {
            return Ok(await _fotoService.GuardarUsuarioAsync(User.ObtenerUsuarioId(), request));
        }

        [Authorize]
        [HttpDelete("foto")]
        public async Task<IActionResult> EliminarFoto()
        {
            await _fotoService.EliminarUsuarioAsync(User.ObtenerUsuarioId());
            return NoContent();
        }
    }
}
