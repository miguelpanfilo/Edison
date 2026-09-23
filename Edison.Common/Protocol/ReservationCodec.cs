using System.Globalization;
using Edison.Common.Models;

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

    public static string EncodeReservationList(IReadOnlyList<ReservationDto> reservations)
    {
        string result = FieldEncoder.EncodeInt(reservations.Count, 4);
        foreach (ReservationDto reservation in reservations)
        {
            result += FieldEncoder.EncodeText(reservation.Id.ToString());
            result += FieldEncoder.EncodeText(reservation.VehicleModelName);
            result += FieldEncoder.EncodeText(reservation.CreationDate.ToString("O", CultureInfo.InvariantCulture));
            result += FieldEncoder.EncodeInt((int)reservation.State, 1);
            result += FieldEncoder.EncodeText(reservation.LastUpdateDate.ToString("O", CultureInfo.InvariantCulture));
        }

        return result;
    }

    public static List<ReservationDto> DecodeReservationList(StringReader reader)
    {
        int count = FieldDecoder.DecodeInt(reader);
        List<ReservationDto> reservations = new List<ReservationDto>(count);

        for (int i = 0; i < count; i++)
        {
            reservations.Add(new ReservationDto
            {
                Id = Guid.Parse(FieldDecoder.DecodeText(reader)),
                VehicleModelName = FieldDecoder.DecodeText(reader),
                CreationDate = DateTime.ParseExact(FieldDecoder.DecodeText(reader), "O", CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind),
                State = (ReservationState)FieldDecoder.DecodeInt(reader),
                LastUpdateDate = DateTime.ParseExact(FieldDecoder.DecodeText(reader), "O", CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind)
            });
        }

        return reservations;
    }
}
