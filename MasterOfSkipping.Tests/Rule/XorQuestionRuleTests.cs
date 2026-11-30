
namespace MasterOfSkipping.Tests;

public class XorQuestionRuleTests
{
    [Theory]
    [InlineData(false, false, false)]
    [InlineData(false, true, true)]
    [InlineData(true, false, true)]
    [InlineData(true, true, false)]
    public void AsksOnlyForOneSubject(
        bool askedA,
        bool askedB,
        bool expected)
    {
        bool[] asked = new bool[Subjects.Count];
        asked[(int)Subject.Calculus] = askedA;
        asked[(int)Subject.Physics] = askedB;

        DayResults yesterday = new DayResults(asked);

        XorQuestionRule rule =
            new XorQuestionRule(Subject.Calculus, Subject.Physics);

        bool result = rule.AskQuestion(yesterday);

        Assert.Equal(expected, result);
    }
}
