namespace MasterOfSkipping;

public class PreviousSubjectQuestionRule(Subject sourceSubject) : IQuestionRule
{
    private readonly Subject _sourceSubject = sourceSubject;

    public bool AskQuestion(DayResults yesterday)
    {
        return yesterday.WasAsked(_sourceSubject);
    }
}