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
}
