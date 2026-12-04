using PrestQR_API.Exceptions;
using PrestQR_API.Models.DTOs;
using PrestQR_API.Models.Entities;
using PrestQR_API.Repositories;

namespace PrestQR_API.Services
{
    public class FotoService : IFotoService
    {
        // Mismos límites que los CHECK de database/fotos.sql. La PWA comprime mucho más que esto
        // (unos 80 KB la foto y 10 KB la miniatura); el límite solo frena archivos sin comprimir.
        public const int MaxBytesFoto = 1024 * 1024;
        public const int MaxBytesMiniatura = 256 * 1024;

        private readonly IFotoRepository _fotos;
        private readonly IEquipoRepository _equipos;
        private readonly IAlumnoRepository _alumnos;

        public FotoService(IFotoRepository fotos, IEquipoRepository equipos, IAlumnoRepository alumnos)
        {
            _fotos = fotos;
            _equipos = equipos;
            _alumnos = alumnos;
        }

        // ---------- Equipos ----------

        public async Task<Foto> ObtenerEquipoAsync(int equipoId, bool miniatura) =>
            await _fotos.ObtenerAsync(DestinoFoto.Equipo, equipoId, miniatura)
            ?? throw new NoEncontradoException($"El equipo {equipoId} no tiene foto.");

        public async Task<FotoGuardadaResponse> GuardarEquipoAsync(int equipoId, SubirFotoRequest request)
        {
            if (await _equipos.ObtenerPorIdAsync(equipoId) is null)
            {
                throw new NoEncontradoException($"El equipo {equipoId} no existe.");
            }
            return await GuardarAsync(DestinoFoto.Equipo, equipoId, request);
        }

        public Task EliminarEquipoAsync(int equipoId) => _fotos.EliminarAsync(DestinoFoto.Equipo, equipoId);

        // ---------- Alumnos (desde el panel del admin) ----------

        public async Task<Foto> ObtenerAlumnoAsync(int alumnoId, bool miniatura) =>
            await ObtenerUsuarioAsync(await UsuarioDeAlumnoAsync(alumnoId), miniatura);

        public async Task<FotoGuardadaResponse> GuardarAlumnoAsync(int alumnoId, SubirFotoRequest request) =>
            await GuardarAsync(DestinoFoto.Usuario, await UsuarioDeAlumnoAsync(alumnoId), request);

        public async Task EliminarAlumnoAsync(int alumnoId) =>
            await _fotos.EliminarAsync(DestinoFoto.Usuario, await UsuarioDeAlumnoAsync(alumnoId));

        // ---------- Perfil propio (admin o alumno) ----------

        public async Task<Foto> ObtenerUsuarioAsync(int usuarioId, bool miniatura) =>
            await _fotos.ObtenerAsync(DestinoFoto.Usuario, usuarioId, miniatura)
            ?? throw new NoEncontradoException("Este usuario no tiene foto de perfil.");

        public Task<FotoGuardadaResponse> GuardarUsuarioAsync(int usuarioId, SubirFotoRequest request) =>
            GuardarAsync(DestinoFoto.Usuario, usuarioId, request);

        public Task EliminarUsuarioAsync(int usuarioId) => _fotos.EliminarAsync(DestinoFoto.Usuario, usuarioId);

        // ---------- Comunes ----------

        private async Task<int> UsuarioDeAlumnoAsync(int alumnoId)
        {
            var alumno = await _alumnos.ObtenerPorIdAsync(alumnoId)
                ?? throw new NoEncontradoException($"El alumno {alumnoId} no existe.");
            return alumno.UsuarioId;
        }

        private async Task<FotoGuardadaResponse> GuardarAsync(DestinoFoto destino, int duenoId, SubirFotoRequest request)
        {
            var foto = await LeerAsync(request.Foto, MaxBytesFoto, "La foto");
            var miniatura = await LeerAsync(request.Miniatura, MaxBytesMiniatura, "La miniatura");

            // El tipo se decide por los primeros bytes del archivo, no por lo que diga el navegador.
            var tipo = DetectarTipo(foto)
                ?? throw new ValidacionException("La foto debe ser una imagen JPEG, PNG o WebP.");
            if (DetectarTipo(miniatura) != tipo)
            {
                throw new ValidacionException("La miniatura debe tener el mismo formato que la foto.");
            }

            var actualizadaEn = await _fotos.GuardarAsync(destino, duenoId, tipo, foto, miniatura);
            return new FotoGuardadaResponse { FotoActualizadaEn = actualizadaEn };
        }

        private static async Task<byte[]> LeerAsync(IFormFile archivo, int maxBytes, string nombre)
        {
            if (archivo.Length == 0)
            {
                throw new ValidacionException($"{nombre} está vacía.");
            }
            if (archivo.Length > maxBytes)
            {
                throw new ValidacionException($"{nombre} pesa más de {maxBytes / 1024} KB. Vuelve a elegirla para que la app la comprima.");
            }

            using var memoria = new MemoryStream((int)archivo.Length);
            await archivo.CopyToAsync(memoria);
            return memoria.ToArray();
        }

        private static string? DetectarTipo(byte[] b)
        {
            if (b.Length >= 3 && b[0] == 0xFF && b[1] == 0xD8 && b[2] == 0xFF)
                return "image/jpeg";
            if (b.Length >= 8 && b[0] == 0x89 && b[1] == 0x50 && b[2] == 0x4E && b[3] == 0x47
                && b[4] == 0x0D && b[5] == 0x0A && b[6] == 0x1A && b[7] == 0x0A)
                return "image/png";
            if (b.Length >= 12 && b[0] == 'R' && b[1] == 'I' && b[2] == 'F' && b[3] == 'F'
                && b[8] == 'W' && b[9] == 'E' && b[10] == 'B' && b[11] == 'P')
                return "image/webp";
            return null;
        }
    }
}
