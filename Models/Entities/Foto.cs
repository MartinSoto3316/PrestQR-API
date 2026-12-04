namespace PrestQR_API.Models.Entities
{
    /// <summary>Bytes de una foto (completa o miniatura) tal como se guardan en fotos_equipo / fotos_usuario.</summary>
    public class Foto
    {
        public string TipoMime { get; set; } = string.Empty;
        public byte[] Contenido { get; set; } = [];
        public DateTime ActualizadaEn { get; set; }
    }

    /// <summary>De quién es la foto. Cada destino tiene su propia tabla.</summary>
    public enum DestinoFoto
    {
        Equipo,
        Usuario
    }
}
