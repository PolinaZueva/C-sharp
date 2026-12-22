namespace MasterOfSkipping;

public class Teacher(Subject subject, IQuestionRule questionRule)
{
    private readonly IQuestionRule _questionRule = questionRule;

    public Subject Subject { get; } = subject;

    internal IQuestionRule QuestionRule => _questionRule;

    public bool AskQuestion(DayResults yesterday)
    {
        return _questionRule.AskQuestion(yesterday);
    }
}