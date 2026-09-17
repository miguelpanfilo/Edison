using System.Text;
using Edison.Common.Models;

namespace Edison.Common.Protocol;

public static class VehiculoCodec
{
    private const int PrecioWidth = 10;
    private const int StockWidth = 5;

    public static string EncodeAlta(VehiculoDto vehiculo)
    {
        return FieldEncoder.EncodeText(vehiculo.NombreModelo)
             + FieldEncoder.EncodeText(vehiculo.Descripcion)
             + FieldEncoder.EncodeInt(vehiculo.Precio, PrecioWidth)
             + FieldEncoder.EncodeDate(vehiculo.FechaEntregaPrometida)
             + FieldEncoder.EncodeInt(vehiculo.Stock, StockWidth);
    }

    public static VehiculoDto DecodeAlta(StringReader reader)
    {
        return new VehiculoDto
        {
            NombreModelo = FieldDecoder.DecodeText(reader),
            Descripcion = FieldDecoder.DecodeText(reader),
            Precio = FieldDecoder.DecodeInt(reader),
            FechaEntregaPrometida = FieldDecoder.DecodeDate(reader),
            Stock = FieldDecoder.DecodeInt(reader)
        };
    }

    public static string EncodeSubidaImagen(string nombreModelo, string extension, long tamanoEnBytes)
    {
        return FieldEncoder.EncodeText(nombreModelo)
             + FieldEncoder.EncodeText(extension)
             + FieldEncoder.EncodeLong(tamanoEnBytes);
    }

    public static SubidaImagen DecodeSubidaImagen(StringReader reader)
    {
        return new SubidaImagen(
            NombreModelo: FieldDecoder.DecodeText(reader),
            Extension: FieldDecoder.DecodeText(reader),
            TamanoEnBytes: FieldDecoder.DecodeLong(reader));
    }

    public record SubidaImagen(string NombreModelo, string Extension, long TamanoEnBytes);

    public static string EncodeModificar(string nombreModelo, VehiculoDto datos)
    {
        return FieldEncoder.EncodeText(nombreModelo)
             + FieldEncoder.EncodeText(datos.Descripcion)
             + FieldEncoder.EncodeInt(datos.Precio, PrecioWidth)
             + FieldEncoder.EncodeDate(datos.FechaEntregaPrometida)
             + FieldEncoder.EncodeInt(datos.Stock, StockWidth);
    }

    public static ModificacionVehiculo DecodeModificar(StringReader reader)
    {
        return new ModificacionVehiculo(
            NombreModelo: FieldDecoder.DecodeText(reader),
            Descripcion: FieldDecoder.DecodeText(reader),
            Precio: FieldDecoder.DecodeInt(reader),
            FechaEntregaPrometida: FieldDecoder.DecodeDate(reader),
            Stock: FieldDecoder.DecodeInt(reader));
    }

    public record ModificacionVehiculo(string NombreModelo, string Descripcion, int Precio, DateTime FechaEntregaPrometida, int Stock);

    public static string EncodeFiltro(FiltroVehiculo filtro)
    {
        return FieldEncoder.EncodeText(filtro.Nombre)
             + FieldEncoder.EncodeInt(filtro.PrecioMinimo, PrecioWidth)
             + FieldEncoder.EncodeInt(filtro.PrecioMaximo, PrecioWidth)
             + FieldEncoder.EncodeInt(filtro.SoloDisponibles ? 1 : 0, 1);
    }

    public static FiltroVehiculo DecodeFiltro(StringReader reader)
    {
        return new FiltroVehiculo
        {
            Nombre = FieldDecoder.DecodeText(reader),
            PrecioMinimo = FieldDecoder.DecodeInt(reader),
            PrecioMaximo = FieldDecoder.DecodeInt(reader),
            SoloDisponibles = FieldDecoder.DecodeInt(reader) == 1
        };
    }

    public static string EncodeListaVehiculos(IReadOnlyList<VehiculoDto> vehiculos)
    {
        StringBuilder sb = new StringBuilder();
        sb.Append(FieldEncoder.EncodeInt(vehiculos.Count, 4));
        foreach (VehiculoDto v in vehiculos)
        {
            sb.Append(FieldEncoder.EncodeText(v.NombreModelo));
            sb.Append(FieldEncoder.EncodeText(v.Descripcion));
            sb.Append(FieldEncoder.EncodeInt(v.Precio, PrecioWidth));
            sb.Append(FieldEncoder.EncodeDate(v.FechaEntregaPrometida));
            sb.Append(FieldEncoder.EncodeInt(v.Stock, StockWidth));
            sb.Append(FieldEncoder.EncodeInt(v.UnidadesReservadas, StockWidth));
            sb.Append(FieldEncoder.EncodeText(v.UsuarioCreador));
            sb.Append(FieldEncoder.EncodeText(v.RutaImagen ?? string.Empty));
        }
        return sb.ToString();
    }

    public static List<VehiculoDto> DecodeListaVehiculos(StringReader reader)
    {
        int count = FieldDecoder.DecodeInt(reader);
        List<VehiculoDto> lista = new List<VehiculoDto>(count);
        for (int i = 0; i < count; i++)
        {
            lista.Add(new VehiculoDto
            {
                NombreModelo = FieldDecoder.DecodeText(reader),
                Descripcion = FieldDecoder.DecodeText(reader),
                Precio = FieldDecoder.DecodeInt(reader),
                FechaEntregaPrometida = FieldDecoder.DecodeDate(reader),
                Stock = FieldDecoder.DecodeInt(reader),
                UnidadesReservadas = FieldDecoder.DecodeInt(reader),
                UsuarioCreador = FieldDecoder.DecodeText(reader),
                RutaImagen = FieldDecoder.DecodeText(reader)
            });
        }
        return lista;
    }
}
