namespace MasterOfSkipping.Tests;

public class FixedQuestionRule(bool wasAsked) : IQuestionRule
{
    public int CallCount { get; private set; }

    public bool AskQuestion(DayResults yesterday)
    {
        CallCount++;
        
        return wasAsked;
    }
}