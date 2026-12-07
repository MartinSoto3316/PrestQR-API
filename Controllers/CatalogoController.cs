using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PrestQR_API.Models.DTOs;
using PrestQR_API.Models.Entities;
using PrestQR_API.Services;

namespace PrestQR_API.Controllers
{
    /// <summary>
    /// Catálogo de equipos para el alumno: solo lectura (lista y foto).
    /// Va aparte de EquiposController para que el alumno no tenga acceso a crear, editar,
    /// eliminar ni escanear. La respuesta no incluye el código QR ni quién tiene un equipo prestado.
    /// </summary>
    [ApiController]
    [Authorize(Roles = Roles.Alumno)]
    [Route("api/catalogo")]
    public class CatalogoController : ControllerBase
    {
        private readonly IEquipoService _equipoService;
        private readonly IFotoService _fotoService;

        public CatalogoController(IEquipoService equipoService, IFotoService fotoService)
        {
            _equipoService = equipoService;
            _fotoService = fotoService;
        }

        /// <summary>Lista los equipos. Filtro opcional: ?estado=disponible|prestado</summary>
        [HttpGet]
        public async Task<ActionResult<IEnumerable<CatalogoEquipoResponse>>> Listar([FromQuery] string? estado)
        {
            var equipos = await _equipoService.ListarAsync(estado);
            return Ok(equipos.Select(CatalogoEquipoResponse.Desde));
        }

        /// <summary>Foto del equipo. ?miniatura=true devuelve la versión chica para las listas.</summary>
        [HttpGet("{id:int}/foto")]
        public async Task<IActionResult> ObtenerFoto(int id, [FromQuery] bool miniatura = false)
        {
            return this.Imagen(await _fotoService.ObtenerEquipoAsync(id, miniatura));
        }
    }
}
