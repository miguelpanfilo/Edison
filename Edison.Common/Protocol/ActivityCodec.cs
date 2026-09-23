using Edison.Common.Models;

namespace Edison.Common.Protocol;

public static class ActivityCodec
{
    public static string EncodeActivityList(IReadOnlyList<ActivityDto> activities)
    {
        string result = FieldEncoder.EncodeInt(activities.Count, 4);

        foreach (ActivityDto activity in activities)
        {
            result += FieldEncoder.EncodeText(activity.Username);
            result += FieldEncoder.EncodeText(activity.ActivityType);
            result += FieldEncoder.EncodeText(activity.Timestamp.ToString("yyyy-MM-dd HH:mm:ss"));
            result += FieldEncoder.EncodeText(activity.Detail);
        }

        return result;
    }

    public static List<ActivityDto> DecodeActivityList(StringReader reader)
    {
        int count = FieldDecoder.DecodeInt(reader);
        List<ActivityDto> activities = new List<ActivityDto>(count);

        for (int i = 0; i < count; i++)
        {
            activities.Add(new ActivityDto
            {
                Username = FieldDecoder.DecodeText(reader),
                ActivityType = FieldDecoder.DecodeText(reader),
                Timestamp = DateTime.Parse(FieldDecoder.DecodeText(reader)),
                Detail = FieldDecoder.DecodeText(reader)
            });
        }

        return activities;
    }
}
