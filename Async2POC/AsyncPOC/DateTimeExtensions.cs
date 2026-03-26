using Google.Protobuf.WellKnownTypes;

public static class DateTimeExtensions
{
    public static Timestamp ToTimestampUtc(this DateTime dateTime)
    {
        if (dateTime.Kind != DateTimeKind.Utc)
        {
            dateTime = dateTime.ToUniversalTime();
        }
        return Timestamp.FromDateTime(dateTime);
    }
}
