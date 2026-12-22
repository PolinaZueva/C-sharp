namespace MasterOfSkipping;

public class XorQuestionRule(Subject subjectA, Subject subjectB) : IQuestionRule
{
    public Subject SubjectA { get; } = subjectA;

    public Subject SubjectB { get; } = subjectB;

    public bool AskQuestion(DayResults yesterday)
    {
        bool askedA = yesterday.WasAsked(SubjectA);
        bool askedB = yesterday.WasAsked(SubjectB);

        return askedA != askedB;
    }
}