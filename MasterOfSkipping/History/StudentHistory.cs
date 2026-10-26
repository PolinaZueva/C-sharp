using System;
using System.Collections.Generic;

namespace MasterOfSkipping;

public class StudentHistory : IReadOnlyStudentHistory
{
    private readonly List<bool[]> _attendance = new List<bool[]>();
    private readonly List<bool?[]> _questions = new List<bool?[]>();

    public void AddDay(bool[] attended, DayResults results)
    {
        bool[] attendanceCopy = (bool[])attended.Clone();
        bool?[] questions = new bool?[Subjects.Count];

        for (int i = 0; i < Subjects.Count; i++)
        {
            if (attendanceCopy[i])
            {
                questions[i] = results.WasAsked(Subjects.All[i]);
            }
        }

        _attendance.Add(attendanceCopy);
        _questions.Add(questions);
    }

    public bool Attended(int day, Subject subject)
    {
        return _attendance[day - 1][(int)subject];
    }

    public bool? WasAsked(int day, Subject subject)
    {
        if (day < 1 || day > _questions.Count)
        {
            return null;
        }

        return _questions[day - 1][(int)subject];
    }
    
}