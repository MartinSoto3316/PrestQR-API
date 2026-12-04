using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PrestQR_API.Models.DTOs;
using PrestQR_API.Models.Entities;
using PrestQR_API.Services;

namespace PrestQR_API.Controllers
{
    [ApiController]
    [Authorize(Roles = Roles.Admin)]
    [Route("api/equipos")]
    public class EquiposController : ControllerBase
    {
        private readonly IEquipoService _equipoService;
        private readonly IFotoService _fotoService;

        public EquiposController(IEquipoService equipoService, IFotoService fotoService)
        {
            _equipoService = equipoService;
            _fotoService = fotoService;
        }

        /// <summary>Lista los equipos. Filtro opcional: ?estado=disponible|prestado</summary>
        [HttpGet]
        public async Task<ActionResult<IEnumerable<Equipo>>> Listar([FromQuery] string? estado)
        {
            return Ok(await _equipoService.ListarAsync(estado));
        }

        [HttpGet("{id:int}")]
        public async Task<ActionResult<Equipo>> ObtenerPorId(int id)
        {
            return Ok(await _equipoService.ObtenerAsync(id));
        }

        /// <summary>Escaneo de QR: devuelve el equipo, su préstamo activo y la acción permitida.</summary>
        [HttpGet("qr/{codigoQr}")]
        public async Task<ActionResult<EscaneoResponse>> Escanear(string codigoQr)
        {
            return Ok(await _equipoService.EscanearAsync(codigoQr));
        }

        [HttpPost]
        public async Task<ActionResult<Equipo>> Crear(CrearEquipoRequest request)
        {
            var equipo = await _equipoService.CrearAsync(request);
            return CreatedAtAction(nameof(ObtenerPorId), new { id = equipo.Id }, equipo);
        }

        [HttpPut("{id:int}")]
        public async Task<ActionResult<Equipo>> Actualizar(int id, ActualizarEquipoRequest request)
        {
            return Ok(await _equipoService.ActualizarAsync(id, request));
        }

        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Eliminar(int id)
        {
            await _equipoService.EliminarAsync(id);
            return NoContent();
        }

        /// <summary>Foto del equipo. ?miniatura=true devuelve la versión chica para las listas.</summary>
        [HttpGet("{id:int}/foto")]
        public async Task<IActionResult> ObtenerFoto(int id, [FromQuery] bool miniatura = false)
        {
            return this.Imagen(await _fotoService.ObtenerEquipoAsync(id, miniatura));
        }

        /// <summary>Crea o reemplaza la foto del equipo (multipart/form-data con "foto" y "miniatura").</summary>
        [HttpPut("{id:int}/foto")]
        [RequestSizeLimit(FotoResultados.MaxBytesPeticion)]
        public async Task<ActionResult<FotoGuardadaResponse>> GuardarFoto(int id, [FromForm] SubirFotoRequest request)
        {
            return Ok(await _fotoService.GuardarEquipoAsync(id, request));
        }

        [HttpDelete("{id:int}/foto")]
        public async Task<IActionResult> EliminarFoto(int id)
        {
            await _fotoService.EliminarEquipoAsync(id);
            return NoContent();
        }
    }
}
