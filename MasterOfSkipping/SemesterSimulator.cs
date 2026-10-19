using System;

namespace MasterOfSkipping;

public class SemesterSimulator
{
    private readonly Student _student;
    private readonly Teacher[] _teachers;
    private readonly ISkipStrategy _strategy;
    private readonly StudentHistory _history;

    private DayResults _yesterday;

    public int CompletedDays { get; private set; }

    public SemesterSimulator(Student student, Teacher[] teachers,ISkipStrategy strategy)
    {
        _student = student;
        _teachers = teachers;
        _strategy = strategy;

        _history = new StudentHistory();

        Subject[] subjects = Enum.GetValues<Subject>();
        int subjectCount = subjects.Length;

        bool[] initialResults = new bool[subjectCount];

        _yesterday = new DayResults(initialResults);
    }

    public void SimulateDay()
    {
        if (_student.IsExpelled)
        {
            return;
        }

        int day = CompletedDays + 1;
        int subjectCount = Enum.GetValues<Subject>().Length;

        bool[] decisions = _strategy.DecideDay(day, _history);

        _student.EatPie();

        bool[] todayAsked = new bool[subjectCount];

        foreach (Teacher teacher in _teachers)
        {
            int subjectIndex = (int)teacher.Subject;

            bool attended = decisions[subjectIndex];
            bool wasAsked = teacher.AskQuestion(_yesterday);

            todayAsked[subjectIndex] = wasAsked;

            ProcessClass(attended, wasAsked);

            if (_student.IsExpelled)
            {
                return;
            }
        }

        DayResults today = new DayResults(todayAsked);

        _history.AddDay(decisions, today); //сохраняем наблюдения студента
        _yesterday = today;

        CompletedDays++;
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
}