namespace Edison.Common.Protocol;

public static class FieldEncoder
{
    public static string EncodeText(string value)
    {
        return value.Length.ToString("D4") + value;
    }

    public static string EncodeInt(int value, int width)
    {
        string formatted = value.ToString().PadLeft(width, '0');
        return formatted.Length.ToString("D4") + formatted;
    }

    public static string EncodeLong(long value)
    {
        string formatted = value.ToString();
        return formatted.Length.ToString("D4") + formatted;
    }

    public static string EncodeDate(DateTime value)
    {
        string formatted = value.ToString("yyyyMMdd");
        return formatted.Length.ToString("D4") + formatted;
    }
}
