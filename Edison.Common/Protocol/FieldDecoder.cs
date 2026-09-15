namespace Edison.Common.Protocol;

public static class FieldDecoder
{
    public static string DecodeText(StringReader reader)
    {
        int length = ReadLength(reader);
        return ReadChars(reader, length);
    }

    public static int DecodeInt(StringReader reader)
    {
        string text = DecodeText(reader);
        return int.Parse(text);
    }

    public static long DecodeLong(StringReader reader)
    {
        string text = DecodeText(reader);
        return long.Parse(text);
    }

    public static DateTime DecodeDate(StringReader reader)
    {
        string text = DecodeText(reader);
        return DateTime.ParseExact(text, "yyyyMMdd", null);
    }

    private static int ReadLength(StringReader reader)
    {
        string length = ReadChars(reader, 4);
        return int.Parse(length);
    }

    private static string ReadChars(StringReader reader, int count)
    {
        char[] buffer = new char[count];
        reader.Read(buffer, 0, count);
        return new string(buffer);
    }
}
