namespace Scoring.Api;

public interface IScoringValidityPolicy
{
    bool IsCurrent(DateOnly completedOn, DateOnly today);
}

public sealed class CalendarDayValidityPolicy : IScoringValidityPolicy
{
    private const int ValidityDays = 90;

    public bool IsCurrent(DateOnly completedOn, DateOnly today)
    {
        var elapsedDays = today.DayNumber - completedOn.DayNumber;
        return elapsedDays is >= 0 and <= ValidityDays;
    }
}
