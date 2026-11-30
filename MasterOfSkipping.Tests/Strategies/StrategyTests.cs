
namespace MasterOfSkipping.Tests;

public class StrategyTests
{
    //посещает занятия при пустой истории
    [Fact]
    public void AttendsWithEmptyHistory()
    {
        Strategy strategy = new Strategy();
        StudentHistory history = new StudentHistory();

        bool[] decisions = strategy.DecideDay(1, history);

        Assert.Equal(6, decisions.Length);
        Assert.All(decisions, decision => Assert.True(decision));
    }

    //прогуливает, когда ни разу не спрашивали
    [Fact]
    public void SkipsWhenNeverAsked()
    {
        Strategy strategy = new Strategy();
        StudentHistory history = new StudentHistory();

        bool[] attended = new bool[Subjects.Count];
        Array.Fill(attended, true);

        bool[] asked = new bool[Subjects.Count];

        for (int i = 0; i < 7; i++)
        {
            history.AddDay(attended, new DayResults(asked));
        }

        bool[] decisions = strategy.DecideDay(8, history);

        Assert.All(decisions, decision => Assert.False(decision));
    }

    //посещает занятия, когда всегда спрашивали
    [Fact]
    public void AttendsWhenAlwaysAsked()
    {
        Strategy strategy = new Strategy();
        StudentHistory history = new StudentHistory();

        bool[] attended = new bool[Subjects.Count];
        Array.Fill(attended, true);

        bool[] asked = new bool[Subjects.Count];
        Array.Fill(asked, true);

        for (int i = 0; i < 7; i++)
        {
            history.AddDay(attended, new DayResults(asked));
        }

        bool[] decisions = strategy.DecideDay(8, history);

        Assert.All(decisions, decision => Assert.True(decision));
    }

    //посещает занятия при смешанной истории
    [Fact]
    public void AttendsWithMixedHistory()
    {
        Strategy strategy = new Strategy();
        StudentHistory history = new StudentHistory();

        bool[] attended = new bool[Subjects.Count];
        Array.Fill(attended, true);

        bool[] asked = new bool[Subjects.Count];

        for (int day = 1; day <= 7; day++)
        {
            Array.Fill(asked, day == 4);
            history.AddDay(attended, new DayResults(asked));
        }

        bool[] decisions = strategy.DecideDay(8, history);

        Assert.All(decisions, decision => Assert.True(decision));
    }

    //принимает одинаковое решение - предсказуемость стратегии
    [Fact]
    public void MakesSameDecision()
    {
        Strategy strategy = new Strategy();
        StudentHistory history = new StudentHistory();

        bool[] attended = new bool[Subjects.Count];
        Array.Fill(attended, true);

        bool[] asked = { true, false, true, false, true, false };

        for (int day = 1; day <= 7; day++)
        {
            history.AddDay(attended, new DayResults(asked));
        }

        bool[] firstDecision = strategy.DecideDay(8, history);
        bool[] secondDecision = strategy.DecideDay(8, history);

        Assert.Equal(firstDecision, secondDecision);
    }

    //принимает решение по каждому предмету отдельно
    [Theory]
    [InlineData(Subject.Calculus)]
    [InlineData(Subject.LinearAlgebra)]
    [InlineData(Subject.DiscreteMath)]
    [InlineData(Subject.Programming)]
    [InlineData(Subject.Physics)]
    [InlineData(Subject.English)]
    public void DecidesEachSubject(Subject subject)
    {
        Strategy strategy = new Strategy();
        StudentHistory history = new StudentHistory();

        bool[] attended = new bool[Subjects.Count];
        Array.Fill(attended, true);

        bool[] asked = new bool[Subjects.Count];
        Array.Fill(asked, true);

        asked[(int)subject] = false;

        for (int day = 1; day <= 7; day++)
        {
            history.AddDay(attended, new DayResults(asked));
        }

        bool[] expected = new bool[Subjects.Count];
        Array.Fill(expected, true);
        expected[(int)subject] = false;

        bool[] decisions = strategy.DecideDay(8, history);

        Assert.Equal(expected, decisions);
    }
    
    //тест про возвращение после прогула
}
