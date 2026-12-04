using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PrestQR_API.Models.DTOs;
using PrestQR_API.Models.Entities;
using PrestQR_API.Services;

namespace PrestQR_API.Controllers
{
    [ApiController]
    [Authorize(Roles = Roles.Admin)]
    [Route("api/alumnos")]
    public class AlumnosController : ControllerBase
    {
        private readonly IAlumnoService _alumnoService;
        private readonly IFotoService _fotoService;

        public AlumnosController(IAlumnoService alumnoService, IFotoService fotoService)
        {
            _alumnoService = alumnoService;
            _fotoService = fotoService;
        }

        /// <summary>Lista los alumnos. Búsqueda opcional por nombre o matrícula: ?buscar=soto</summary>
        [HttpGet]
        public async Task<ActionResult<IEnumerable<Alumno>>> Listar([FromQuery] string? buscar)
        {
            return Ok(await _alumnoService.ListarAsync(buscar));
        }

        [HttpGet("{id:int}")]
        public async Task<ActionResult<Alumno>> ObtenerPorId(int id)
        {
            return Ok(await _alumnoService.ObtenerAsync(id));
        }

        /// <summary>Historial de préstamos del alumno (activos y completados).</summary>
        [HttpGet("{id:int}/prestamos")]
        public async Task<ActionResult<IEnumerable<Prestamo>>> ListarPrestamos(int id)
        {
            return Ok(await _alumnoService.ListarPrestamosAsync(id));
        }

        [HttpPost]
        public async Task<ActionResult<Alumno>> Crear(CrearAlumnoRequest request)
        {
            var alumno = await _alumnoService.CrearAsync(request);
            return CreatedAtAction(nameof(ObtenerPorId), new { id = alumno.Id }, alumno);
        }

        [HttpPut("{id:int}")]
        public async Task<ActionResult<Alumno>> Actualizar(int id, ActualizarAlumnoRequest request)
        {
            return Ok(await _alumnoService.ActualizarAsync(id, request));
        }

        /// <summary>Activa o desactiva la cuenta. Los alumnos no se borran porque tienen historial.</summary>
        [HttpPatch("{id:int}/activo")]
        public async Task<ActionResult<Alumno>> CambiarActivo(int id, CambiarActivoRequest request)
        {
            return Ok(await _alumnoService.CambiarActivoAsync(id, request.Activo!.Value));
        }

        /// <summary>Asigna una contraseña nueva al alumno (por ejemplo, si olvidó la suya).</summary>
        [HttpPatch("{id:int}/password")]
        public async Task<IActionResult> RestablecerPassword(int id, RestablecerPasswordRequest request)
        {
            await _alumnoService.RestablecerPasswordAsync(id, request.Password);
            return NoContent();
        }

        /// <summary>Foto de perfil del alumno. El alumno puede cambiarla desde su perfil; el admin la revisa, reemplaza o quita aquí.</summary>
        [HttpGet("{id:int}/foto")]
        public async Task<IActionResult> ObtenerFoto(int id, [FromQuery] bool miniatura = false)
        {
            return this.Imagen(await _fotoService.ObtenerAlumnoAsync(id, miniatura));
        }

        [HttpPut("{id:int}/foto")]
        [RequestSizeLimit(FotoResultados.MaxBytesPeticion)]
        public async Task<ActionResult<FotoGuardadaResponse>> GuardarFoto(int id, [FromForm] SubirFotoRequest request)
        {
            return Ok(await _fotoService.GuardarAlumnoAsync(id, request));
        }

        /// <summary>Quita la foto del alumno (por ejemplo, si no es apropiada o no permite identificarlo).</summary>
        [HttpDelete("{id:int}/foto")]
        public async Task<IActionResult> EliminarFoto(int id)
        {
            await _fotoService.EliminarAlumnoAsync(id);
            return NoContent();
        }
    }
}
