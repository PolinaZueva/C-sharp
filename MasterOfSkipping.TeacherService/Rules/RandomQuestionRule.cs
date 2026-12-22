using System;

namespace MasterOfSkipping;

public class RandomQuestionRule(Random random) : IQuestionRule
{
    private readonly Random _random = random;

    public bool AskQuestion(DayResults yesterday)
    {
        return _random.Next(2) == 1;
    }
}