namespace Edison.Common.Protocol;

public static class ReservationCodec
{
    public static string EncodeRequest(string vehicleModelName)
    {
        return FieldEncoder.EncodeText(vehicleModelName);
    }

    public static string DecodeRequest(StringReader reader)
    {
        return FieldDecoder.DecodeText(reader);
    }

    public static string EncodeConfirmation(Guid reservationId)
    {
        return FieldEncoder.EncodeText(reservationId.ToString());
    }

    public static Guid DecodeConfirmation(StringReader reader)
    {
        return Guid.Parse(FieldDecoder.DecodeText(reader));
    }

    public static string EncodeCancellation(Guid reservationId)
    {
        return FieldEncoder.EncodeText(reservationId.ToString());
    }

    public static Guid DecodeCancellation(StringReader reader)
    {
        return Guid.Parse(FieldDecoder.DecodeText(reader));
    }
}
