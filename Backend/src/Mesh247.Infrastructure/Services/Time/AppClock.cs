using Mesh247.Application.Common.Options;
using Mesh247.Application.Interfaces.Services;
using Microsoft.Extensions.Options;

namespace Mesh247.Infrastructure.Services.Time;

public sealed class AppClock : IAppClock
{
    private readonly TimeZoneInfo _timeZone;

    public AppClock(IOptions<ApplicationTimeOptions> options)
    {
        ArgumentNullException.ThrowIfNull(options);
        var timeZoneId = options.Value?.TimeZoneId;
        if (string.IsNullOrWhiteSpace(timeZoneId))
        {
            throw new InvalidOperationException("ApplicationTime:TimeZoneId must be configured.");
        }

        _timeZone = ResolveTimeZone(timeZoneId);
    }

    public DateTime UtcNow => DateTime.UtcNow;

    public DateOnly GetLocalDate(DateTime utcDateTime)
    {
        var utc = DateTime.SpecifyKind(utcDateTime, DateTimeKind.Utc);
        var local = TimeZoneInfo.ConvertTimeFromUtc(utc, _timeZone);
        return DateOnly.FromDateTime(local);
    }

    public (DateTime StartUtc, DateTime EndUtc) GetUtcBoundsForLocalDate(DateOnly localDate)
    {
        var startUtc = ConvertLocalDayStartToUtc(localDate);
        var endUtc = ConvertLocalDayStartToUtc(localDate.AddDays(1));
        return (startUtc, endUtc);
    }

    private DateTime ConvertLocalDayStartToUtc(DateOnly localDate)
    {
        var localMidnight = localDate.ToDateTime(TimeOnly.MinValue, DateTimeKind.Unspecified);

        // Handle DST spring-forward transitions where 00:00 is skipped (e.g. Egypt DST).
        while (_timeZone.IsInvalidTime(localMidnight))
        {
            localMidnight = localMidnight.AddMinutes(1);
        }

        // Handle DST fall-back transitions where 00:00 occurs twice: pick the earlier UTC instant.
        if (_timeZone.IsAmbiguousTime(localMidnight))
        {
            var maxOffset = _timeZone.GetAmbiguousTimeOffsets(localMidnight).Max();
            return DateTime.SpecifyKind(localMidnight - maxOffset, DateTimeKind.Utc);
        }

        return DateTime.SpecifyKind(
            TimeZoneInfo.ConvertTimeToUtc(localMidnight, _timeZone),
            DateTimeKind.Utc);
    }

    public static bool TryResolveTimeZone(string? timeZoneId, out TimeZoneInfo? timeZone)
    {
        timeZone = null;
        if (string.IsNullOrWhiteSpace(timeZoneId))
        {
            return false;
        }

        try
        {
            timeZone = ResolveTimeZone(timeZoneId);
            return true;
        }
        catch (TimeZoneNotFoundException)
        {
            return false;
        }
        catch (InvalidTimeZoneException)
        {
            return false;
        }
    }

    private static TimeZoneInfo ResolveTimeZone(string timeZoneId)
    {
        var trimmed = timeZoneId.Trim();
        try
        {
            return TimeZoneInfo.FindSystemTimeZoneById(trimmed);
        }
        catch (TimeZoneNotFoundException) when (string.Equals(trimmed, "Africa/Cairo", StringComparison.OrdinalIgnoreCase))
        {
            return TimeZoneInfo.FindSystemTimeZoneById("Egypt Standard Time");
        }
    }
}
