using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace MasterOfSkipping;

public class SemesterSimulator
{
    private readonly int _semesterId;
    private readonly Student _student;
    private readonly TeacherClient _teacherClient;
    private readonly ISkipStrategy _strategy;
    private readonly StudentHistory _history;

    public int CompletedDays { get; private set; }

    public const int SemesterDays = 100;

    public SemesterSimulator(
        int semesterId,
        Student student,
        TeacherClient teacherClient,
        ISkipStrategy strategy)
    {
        _semesterId = semesterId;
        _student = student;
        _teacherClient = teacherClient;
        _strategy = strategy;
        _history = new StudentHistory();
    }

    public async Task<IReadOnlyList<LessonResult>> SimulateDayAsync(
        CancellationToken cancellationToken)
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

        foreach (Subject subject in Subjects.All)
        {
            int subjectIndex = (int)subject;

            bool attended = decisions[subjectIndex];

            bool wasAsked = await _teacherClient.AskAsync(
                _semesterId,
                day,
                subject,
                cancellationToken);

            todayAsked[subjectIndex] = wasAsked;

            lessons.Add(new LessonResult(
                subject,
                attended,
                wasAsked));

            ProcessClass(attended, wasAsked);

            if (_student.IsExpelled)
            {
                return lessons;
            }
        }

        DayResults today = new DayResults(todayAsked);

        _history.AddDay(decisions, today);

        CompletedDays++;

        return lessons;
    }

    private void ProcessClass(bool attended, bool wasAsked)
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

    internal void RestoreHistory(
        IReadOnlyList<LessonResult[]> days)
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

            _history.AddDay(
                attended,
                new DayResults(asked));

            CompletedDays++;
        }
    }
}