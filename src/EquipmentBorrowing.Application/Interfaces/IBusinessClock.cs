namespace EquipmentBorrowing.Application.Interfaces;

/// <summary>Provides the local calendar date used by borrowing business rules.</summary>
public interface IBusinessClock
{
    DateOnly Today { get; }
}

public sealed class SystemBusinessClock : IBusinessClock
{
    public DateOnly Today => DateOnly.FromDateTime(DateTime.Today);
}

public sealed class FixedBusinessClock(DateOnly today) : IBusinessClock
{
    public DateOnly Today { get; } = today;
}
