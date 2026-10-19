using System;

namespace MasterOfSkipping;

public class Strategy : ISkipStrategy
{
    public string Name => "Всегда ходить";

    public bool[] DecideDay(int day, IReadOnlyStudentHistory history)
    {
        bool[] decisions = new bool[Enum.GetValues<Subject>().Length];

        for (int i = 0; i < decisions.Length; i++)
        {
            decisions[i] = true;
        }

        return decisions;
    }
}