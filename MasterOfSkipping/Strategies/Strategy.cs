using System;

namespace MasterOfSkipping;

public class Strategy : ISkipStrategy
{
    private const int LearningDays = 7;
    public string Name => "Неделя наблюдений";

    public bool[] DecideDay(int day, IReadOnlyStudentHistory history)
    {
        bool[] decisions = new bool[Subjects.Count];

        foreach (Subject subject in Subjects.All)
        {
            decisions[(int)subject] = ShouldAttend(day, subject, history);
        }

        return decisions;
    }

    private bool ShouldAttend(int day, Subject subject, IReadOnlyStudentHistory history)
    {
        if (day <= LearningDays)  //первые 7 дней без прогулов
        {
            return true;
        }

        for (int previousDay = day - LearningDays; previousDay < day; previousDay++)
        {
            if (history.WasAsked(previousDay, subject) != false)
            {
                return true;
            }
        }

        return false;
    }
}