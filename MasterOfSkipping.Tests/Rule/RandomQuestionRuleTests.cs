
namespace MasterOfSkipping.Tests;

public class RandomQuestionRuleTests
{
    [Theory]
    [InlineData(0, false)]
    [InlineData(1, true)]
    public void AsksByRandomValue(int value, bool expected)
    {
        SequenceRandom random = new SequenceRandom(value);
        RandomQuestionRule rule = new RandomQuestionRule(random);
        DayResults yesterday = new DayResults(new bool[Subjects.Count]);

        bool result = rule.AskQuestion(yesterday);

        Assert.Equal(expected, result);
    }

    [Fact]
    public void FollowsRandomSequence()
    {
        SequenceRandom random = new SequenceRandom(0, 1, 1, 0);
        RandomQuestionRule rule = new RandomQuestionRule(random);
        DayResults yesterday = new DayResults(new bool[Subjects.Count]);

        Assert.False(rule.AskQuestion(yesterday));
        Assert.True(rule.AskQuestion(yesterday));
        Assert.True(rule.AskQuestion(yesterday));
        Assert.False(rule.AskQuestion(yesterday));
    }

    //случайное правило действительно не зависит от предыдущего дня
    [Theory]
    [InlineData(0, false)]
    [InlineData(1, true)]
    public void DoesNotDependOnYesterday(int value, bool expected)
    {
        SequenceRandom random = new SequenceRandom(value, value);
        RandomQuestionRule rule = new RandomQuestionRule(random);

        DayResults firstDay = new DayResults(
            new bool[Subjects.Count]);

        DayResults secondDay = new DayResults(
            new bool[] { true, true, true, true, true, true });

        bool firstResult = rule.AskQuestion(firstDay);
        bool secondResult = rule.AskQuestion(secondDay);

        Assert.Equal(expected, firstResult);
        Assert.Equal(expected, secondResult);
    }
}
