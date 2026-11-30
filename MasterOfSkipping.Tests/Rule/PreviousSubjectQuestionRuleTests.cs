
namespace MasterOfSkipping.Tests;

public class PreviousSubjectQuestionRuleTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void FollowsPreviousSubject(bool wasAsked)
    {
        bool[] asked = new bool[Subjects.Count];
        asked[(int)Subject.Programming] = wasAsked;
        asked[(int)Subject.Calculus] = !wasAsked;

        DayResults yesterday = new DayResults(asked);

        PreviousSubjectQuestionRule rule =
            new PreviousSubjectQuestionRule(Subject.Programming);

        bool result = rule.AskQuestion(yesterday);

        Assert.Equal(wasAsked, result);
    }
}
