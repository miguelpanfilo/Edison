using Edison.Common.Models;

namespace Edison.Common.Protocol;

public static class VehicleCodec
{
    private const int PriceWidth = 10;
    private const int StockWidth = 5;

    public static string EncodeAdd(VehicleDto vehicle)
    {
        return FieldEncoder.EncodeText(vehicle.ModelName)
             + FieldEncoder.EncodeText(vehicle.Description)
             + FieldEncoder.EncodeInt(vehicle.Price, PriceWidth)
             + FieldEncoder.EncodeDate(vehicle.PromisedDeliveryDate)
             + FieldEncoder.EncodeInt(vehicle.Stock, StockWidth);
    }

    public static VehicleDto DecodeAdd(StringReader reader)
    {
        return new VehicleDto
        {
            ModelName = FieldDecoder.DecodeText(reader),
            Description = FieldDecoder.DecodeText(reader),
            Price = FieldDecoder.DecodeInt(reader),
            PromisedDeliveryDate = FieldDecoder.DecodeDate(reader),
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

    public static string EncodeUpdate(string modelName, VehicleDto data)
    {
        return FieldEncoder.EncodeText(modelName)
             + FieldEncoder.EncodeText(data.Description)
             + FieldEncoder.EncodeInt(data.Price, PriceWidth)
             + FieldEncoder.EncodeDate(data.PromisedDeliveryDate)
             + FieldEncoder.EncodeInt(data.Stock, StockWidth);
    }

    public static VehicleUpdate DecodeUpdate(StringReader reader)
    {
        return new VehicleUpdate(
            ModelName: FieldDecoder.DecodeText(reader),
            Description: FieldDecoder.DecodeText(reader),
            Price: FieldDecoder.DecodeInt(reader),
            PromisedDeliveryDate: FieldDecoder.DecodeDate(reader),
            Stock: FieldDecoder.DecodeInt(reader));
    }

    public record VehicleUpdate(string ModelName, string Description, int Price, DateTime PromisedDeliveryDate, int Stock);

    public static string EncodeDelete(string modelName)
    {
        return FieldEncoder.EncodeText(modelName);
    }

    public static string DecodeDelete(StringReader reader)
    {
        return FieldDecoder.DecodeText(reader);
    }
}
