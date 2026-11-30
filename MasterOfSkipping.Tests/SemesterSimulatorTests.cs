
namespace MasterOfSkipping.Tests;

public class SemesterSimulatorTests
{
    //присутствовал, спрашивали, удовольствие, отчислен, завершено дней
    [Theory]
    [InlineData(true, true, 1, false, 1)]
    [InlineData(true, false, 1, false, 1)]
    [InlineData(false, false, 2, false, 1)]
    [InlineData(false, true, 0, true, 0)]
    public void ChecksClassResult(bool attended, bool wasAsked, int expectedPleasure, bool expectedExpelled, int expectedDays)
    {
        Student student = new Student();

        bool[] decisions = new bool[Subjects.Count];
        Array.Fill(decisions, true);
        decisions[(int)Subject.Calculus] = attended;

        FixedSkipStrategy strategy = new FixedSkipStrategy(decisions);

        Teacher[] teachers = new Teacher[Subjects.Count];

        foreach (Subject subject in Subjects.All)
        {
            bool question = subject == Subject.Calculus && wasAsked;

            teachers[(int)subject] =
                new Teacher(subject, new FixedQuestionRule(question));
        }

        SemesterSimulator simulator =
            new SemesterSimulator(student, teachers, strategy);

        simulator.SimulateDay();

        Assert.Equal(expectedPleasure, student.TotalPleasure);
        Assert.Equal(expectedExpelled, student.IsExpelled);
        Assert.Equal(expectedDays, simulator.CompletedDays);
    }

    //преподаватели используют результаты именно вчерашнего дня, а не сегодняшнего
    [Fact]
    public void UpdatesYesterday()
    {
        Student student = new Student();

        bool[] decisions = new bool[Subjects.Count];
        Array.Fill(decisions, true);
        decisions[(int)Subject.LinearAlgebra] = false;

        FixedSkipStrategy strategy = new FixedSkipStrategy(decisions);

        Teacher[] teachers = new Teacher[Subjects.Count];

        foreach (Subject subject in Subjects.All)
        {
            teachers[(int)subject] =
                new Teacher(subject, new FixedQuestionRule(false));
        }

        SequenceRandom random = new SequenceRandom(1, 0);

        teachers[(int)Subject.Calculus] =
            new Teacher(Subject.Calculus, new RandomQuestionRule(random));

        teachers[(int)Subject.LinearAlgebra] =
            new Teacher(
                Subject.LinearAlgebra,
                new PreviousSubjectQuestionRule(Subject.Calculus));

        SemesterSimulator simulator =
            new SemesterSimulator(student, teachers, strategy);

        simulator.SimulateDay();

        Assert.False(student.IsExpelled);
        Assert.Equal(2, student.TotalPleasure);
        Assert.Equal(1, simulator.CompletedDays);

        simulator.SimulateDay();

        Assert.True(student.IsExpelled);
        Assert.Equal(0, student.TotalPleasure);
        Assert.Equal(1, simulator.CompletedDays);
    }

    //останавливается симуляция, если студент отчислен
    [Fact]
    public void StopsAfterExpulsion()
    {
        Student student = new Student();

        bool[] decisions = new bool[Subjects.Count];
        Array.Fill(decisions, true);
        decisions[(int)Subject.Calculus] = false;

        FixedSkipStrategy strategy = new FixedSkipStrategy(decisions);
        FixedQuestionRule fixedRule = new FixedQuestionRule(false);

        Teacher[] teachers = new Teacher[Subjects.Count];

        foreach (Subject subject in Subjects.All)
        {
            teachers[(int)subject] =
                new Teacher(subject, fixedRule);
        }

        SequenceRandom random = new SequenceRandom(0, 0, 1);

        teachers[(int)Subject.Calculus] =
            new Teacher(Subject.Calculus, new RandomQuestionRule(random));

        SemesterSimulator simulator =
            new SemesterSimulator(student, teachers, strategy);

        simulator.SimulateDay();
        simulator.SimulateDay();

        Assert.Equal(4, student.TotalPleasure);
        Assert.False(student.IsExpelled);
        Assert.Equal(2, simulator.CompletedDays);

        simulator.SimulateDay();

        Assert.True(student.IsExpelled);
        Assert.Equal(0, student.TotalPleasure);
        Assert.Equal(2, simulator.CompletedDays);
        Assert.Equal(10, fixedRule.CallCount);
        Assert.Equal(3, strategy.CallCount);

        simulator.SimulateDay();
        simulator.SimulateDay();

        Assert.True(student.IsExpelled);
        Assert.Equal(0, student.TotalPleasure);
        Assert.Equal(2, simulator.CompletedDays);
        Assert.Equal(10, fixedRule.CallCount);
        Assert.Equal(3, strategy.CallCount);
    }

}
