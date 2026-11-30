namespace MasterOfSkipping.Tests;

public class FixedSkipStrategy(bool[] decisions) : ISkipStrategy
{
    public string Name => "Тестовая стратегия";

    public int CallCount { get; private set; }

    public bool[] DecideDay(int day, IReadOnlyStudentHistory history)
    {
        CallCount++;

        return (bool[])decisions.Clone();
    }
}