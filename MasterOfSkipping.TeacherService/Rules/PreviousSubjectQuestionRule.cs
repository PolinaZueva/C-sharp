namespace MasterOfSkipping;

public class PreviousSubjectQuestionRule(Subject sourceSubject) : IQuestionRule
{
    public Subject SourceSubject { get; } = sourceSubject;

    public bool AskQuestion(DayResults yesterday)
    {
        return yesterday.WasAsked(SourceSubject);
    }
}