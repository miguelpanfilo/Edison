namespace Edison.Common.Models;

public class VehiculoDto
{
    public string NombreModelo { get; set; } = string.Empty;
    public string Descripcion { get; set; } = string.Empty;
    public int Precio { get; set; }
    public DateTime FechaEntregaPrometida { get; set; }
    public int Stock { get; set; }
    public int UnidadesReservadas { get; set; }
    public string? RutaImagen { get; set; }
    public string UsuarioCreador { get; set; } = string.Empty;

    public bool TieneImagen => !string.IsNullOrEmpty(RutaImagen);
}
