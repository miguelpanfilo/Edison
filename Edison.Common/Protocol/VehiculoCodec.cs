using Edison.Common.Models;

namespace Edison.Common.Protocol;

public static class VehiculoCodec
{
    private const int PriceWidth = 10;
    private const int StockWidth = 5;

    public static string EncodeAdd(VehiculoDto vehicle)
    {
        return FieldEncoder.EncodeText(vehicle.NombreModelo)
             + FieldEncoder.EncodeText(vehicle.Descripcion)
             + FieldEncoder.EncodeInt(vehicle.Precio, PriceWidth)
             + FieldEncoder.EncodeDate(vehicle.FechaEntregaPrometida)
             + FieldEncoder.EncodeInt(vehicle.Stock, StockWidth);
    }

    public static VehiculoDto DecodeAdd(StringReader reader)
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

    public static string EncodeUploadImage(string modelName, string extension, long tamanoEnBytes)
    {
        return FieldEncoder.EncodeText(modelName)
             + FieldEncoder.EncodeText(extension)
             + FieldEncoder.EncodeLong(tamanoEnBytes);
    }

    public static ImageUpload DecodeUploadImage(StringReader reader)
    {
        return new ImageUpload(
            ModelName: FieldDecoder.DecodeText(reader),
            Extension: FieldDecoder.DecodeText(reader),
            SizeInBytes: FieldDecoder.DecodeLong(reader));
    }

    public record ImageUpload(string ModelName, string Extension, long SizeInBytes);

    public static string EncodeModificar(string modelName, VehiculoDto datos)
    {
        return FieldEncoder.EncodeText(modelName)
             + FieldEncoder.EncodeText(datos.Descripcion)
             + FieldEncoder.EncodeInt(datos.Precio, PriceWidth)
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
