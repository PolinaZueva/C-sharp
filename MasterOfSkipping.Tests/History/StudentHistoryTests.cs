
namespace MasterOfSkipping.Tests;

public class StudentHistoryTests
{
    [Theory]
    [InlineData(true, true, true)]
    [InlineData(true, false, false)]
    [InlineData(false, true, null)]
    [InlineData(false, false, null)]
    public void SavesStudentObservation(
        bool attended,
        bool asked,
        bool? expectedQuestion)
    {
        StudentHistory history = new StudentHistory();

        bool[] attendance = new bool[Subjects.Count];
        bool[] questions = new bool[Subjects.Count];

        attendance[(int)Subject.Calculus] = attended;
        questions[(int)Subject.Calculus] = asked;

        DayResults results = new DayResults(questions);

        history.AddDay(attendance, results);

        Assert.Equal(attended, history.Attended(1, Subject.Calculus));
        Assert.Equal(expectedQuestion, history.WasAsked(1, Subject.Calculus));
    }

    [Fact]
    public void EmptyHistoryReturnsNull()
    {
        StudentHistory history = new StudentHistory();

        Assert.Null(history.WasAsked(1, Subject.Calculus));
    }

    //результаты разных дней не смешиваются
    [Fact]
    public void SavesDifferentDays()   
    {
        StudentHistory history = new StudentHistory();

        bool[] attendance = { true, true, true, true, true, true };

        bool[] firstDay = new bool[Subjects.Count];
        bool[] secondDay = new bool[Subjects.Count];

        secondDay[(int)Subject.Calculus] = true;

        history.AddDay(attendance, new DayResults(firstDay));
        history.AddDay(attendance, new DayResults(secondDay));

        Assert.False(history.WasAsked(1, Subject.Calculus));
        Assert.True(history.WasAsked(2, Subject.Calculus));
    }

    //изменение исходного массива не влияет на историю
    [Fact]
    public void CopiesAttendance()
    {
        StudentHistory history = new StudentHistory();

        bool[] attendance = new bool[Subjects.Count];
        bool[] questions = new bool[Subjects.Count];

        history.AddDay(attendance, new DayResults(questions));

        attendance[(int)Subject.Calculus] = true;

        Assert.False(history.Attended(1, Subject.Calculus));
    }
}
