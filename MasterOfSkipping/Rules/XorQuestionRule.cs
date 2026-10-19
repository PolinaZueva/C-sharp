using System;

namespace MasterOfSkipping;

public class XorQuestionRule(Subject subjectA, Subject subjectB) : IQuestionRule
{
    private readonly Subject _subjectA = subjectA;
    private readonly Subject _subjectB = subjectB;

    public bool AskQuestion(DayResults yesterday)
    {
        bool askedA = yesterday.WasAsked(_subjectA);
        bool askedB = yesterday.WasAsked(_subjectB);

        return askedA != askedB;
    }
}