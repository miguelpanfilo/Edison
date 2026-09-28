using Edison.Common.Models;

namespace Edison.Common.Protocol;

public static class VehicleCodec
{
    public static string EncodeFilter(VehicleFilter filter)
    {
        return FieldEncoder.EncodeText(filter.ModelName)
             + FieldEncoder.EncodeInt(filter.MinPrice, PriceWidth)
             + FieldEncoder.EncodeInt(filter.MaxPrice, PriceWidth)
             + FieldEncoder.EncodeInt(filter.OnlyAvailable ? 1 : 0, 1);
    }

    public static VehicleFilter DecodeFilter(StringReader reader)
    {
        return new VehicleFilter
        {
            ModelName     = FieldDecoder.DecodeText(reader),
            MinPrice      = FieldDecoder.DecodeInt(reader),
            MaxPrice      = FieldDecoder.DecodeInt(reader),
            OnlyAvailable = FieldDecoder.DecodeInt(reader) == 1
        };
    }

    public static string EncodeVehicleList(IReadOnlyList<VehicleDto> vehicles)
    {
        string encoded = FieldEncoder.EncodeInt(vehicles.Count, 5);
        foreach (var v in vehicles)
            encoded += EncodeVehicleDetail(v);
        return encoded;
    }

    public static IReadOnlyList<VehicleDetail> DecodeVehicleList(StringReader reader)
    {
        int count = FieldDecoder.DecodeInt(reader);
        var list = new List<VehicleDetail>(count);
        for (int i = 0; i < count; i++)
            list.Add(DecodeVehicleDetail(reader));
        return list.AsReadOnly();
    }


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

    public static string EncodeGetVehicleRequest(string modelName)
    {
        return FieldEncoder.EncodeText(modelName);
    }

    public static string DecodeGetVehicleRequest(StringReader reader)
    {
        return FieldDecoder.DecodeText(reader);
    }

    public static string EncodeVehicleDetail(VehicleDto vehicle)
    {
        int availableUnits = vehicle.Stock - vehicle.ReservedUnits;
        return FieldEncoder.EncodeText(vehicle.ModelName)
             + FieldEncoder.EncodeText(vehicle.Description)
             + FieldEncoder.EncodeInt(vehicle.Price, PriceWidth)
             + FieldEncoder.EncodeDate(vehicle.PromisedDeliveryDate)
             + FieldEncoder.EncodeInt(vehicle.Stock, StockWidth)
             + FieldEncoder.EncodeInt(availableUnits, StockWidth)
             + FieldEncoder.EncodeText(vehicle.CreatorUsername)
             + FieldEncoder.EncodeInt(vehicle.ImagePath != null ? 1 : 0, 1);
    }

    public static VehicleDetail DecodeVehicleDetail(StringReader reader)
    {
        return new VehicleDetail(
            ModelName: FieldDecoder.DecodeText(reader),
            Description: FieldDecoder.DecodeText(reader),
            Price: FieldDecoder.DecodeInt(reader),
            PromisedDeliveryDate: FieldDecoder.DecodeDate(reader),
            Stock: FieldDecoder.DecodeInt(reader),
            AvailableUnits: FieldDecoder.DecodeInt(reader),
            CreatorUsername: FieldDecoder.DecodeText(reader),
            HasImage: FieldDecoder.DecodeInt(reader) == 1);
    }

    public record VehicleDetail(
        string ModelName,
        string Description,
        int Price,
        DateTime PromisedDeliveryDate,
        int Stock,
        int AvailableUnits,
        string CreatorUsername,
        bool HasImage);

    public static string EncodeDownloadImageMeta(string extension, long sizeInBytes)
    {
        return FieldEncoder.EncodeText(extension) + FieldEncoder.EncodeLong(sizeInBytes);
    }

    public static DownloadImageMeta DecodeDownloadImageMeta(StringReader reader)
    {
        return new DownloadImageMeta(
            Extension:   FieldDecoder.DecodeText(reader),
            SizeInBytes: FieldDecoder.DecodeLong(reader));
    }

    public record DownloadImageMeta(string Extension, long SizeInBytes);
}
