using System;
using System.Collections.Generic;

namespace MasterOfSkipping;

public class SemesterSimulator
{
    private readonly Student _student;
    private readonly Teacher[] _teachers;
    private readonly ISkipStrategy _strategy;
    private readonly StudentHistory _history;

    private DayResults _yesterday;

    public int CompletedDays { get; private set; }

    public const int SemesterDays = 100;

    public SemesterSimulator(Student student, Teacher[] teachers,ISkipStrategy strategy)
    {
        _student = student;
        _teachers = teachers;
        _strategy = strategy;

        _history = new StudentHistory();

        bool[] initialResults = new bool[Subjects.Count];
        _yesterday = new DayResults(initialResults);
    }

    public IReadOnlyList<LessonResult> SimulateDay()
    {
        List<LessonResult> lessons = new List<LessonResult>();

        if (_student.IsExpelled || CompletedDays >= SemesterDays)
        {
            return lessons;
        }

        int day = CompletedDays + 1;

        bool[] decisions = _strategy.DecideDay(day, _history);

        _student.EatPie();

        bool[] todayAsked = new bool[Subjects.Count];

        foreach (Teacher teacher in _teachers)
        {
            int subjectIndex = (int)teacher.Subject;

            bool attended = decisions[subjectIndex];
            bool wasAsked = teacher.AskQuestion(_yesterday);

            todayAsked[subjectIndex] = wasAsked;

            lessons.Add(new LessonResult(
                teacher.Subject,
                attended,
                wasAsked));

            ProcessClass(attended, wasAsked);

            if (_student.IsExpelled)
            {
                return lessons;
            }
        }

        DayResults today = new DayResults(todayAsked);

        _history.AddDay(decisions, today); //сохраняем наблюдения студента
        _yesterday = today;

        CompletedDays++;
        return lessons;
    }

    private void ProcessClass(bool attended, bool wasAsked) //последсвтия одной пары
    {
        if (attended)
        {
            return;
        }

        if (wasAsked)
        {
            _student.Expell();
        }
        else
        {
            _student.SkipSafely();            
        }        
    }

    internal void RestoreHistory(IReadOnlyList<LessonResult[]> days)
    {
        if (CompletedDays != 0)
        {
            throw new InvalidOperationException(
                "Симуляция уже началась.");
        }

        foreach (LessonResult[] lessons in days)
        {
            bool[] attended = new bool[Subjects.Count];
            bool[] asked = new bool[Subjects.Count];

            foreach (LessonResult lesson in lessons)
            {
                int index = (int)lesson.Subject;

                attended[index] = lesson.Attended;
                asked[index] = lesson.WasAsked;
            }

            DayResults results = new DayResults(asked);

            _history.AddDay(attended, results);
            _yesterday = results;

            CompletedDays++;
        }
    }
}