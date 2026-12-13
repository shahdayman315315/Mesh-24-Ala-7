namespace Mesh247.Application.Interfaces.Services;

public interface IAppClock
{
    DateTime UtcNow { get; }

    DateOnly GetLocalDate(DateTime utcDateTime);

    (DateTime StartUtc, DateTime EndUtc) GetUtcBoundsForLocalDate(DateOnly localDate);
}
