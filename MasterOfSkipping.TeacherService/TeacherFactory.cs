namespace MasterOfSkipping;

public class TeacherFactory
{
    public TeacherRuleDto CreateRule(Subject subject)
    {
        int ruleType = Random.Shared.Next(3);

        switch (ruleType)
        {
            case 0:
                return new TeacherRuleDto(
                    subject,
                    RuleType.Random,
                    null,
                    null);

            case 1:
                Subject subjectA = GetRandomSubject();

                return new TeacherRuleDto(
                    subject,
                    RuleType.PreviousSubject,
                    subjectA,
                    null);

            case 2:
                Subject first = GetRandomSubject();
                Subject second;

                do
                {
                    second = GetRandomSubject();
                }
                while (first == second);

                return new TeacherRuleDto(
                    subject,
                    RuleType.Xor,
                    first,
                    second);

            default:
                throw new InvalidOperationException();
        }
    }

    private Subject GetRandomSubject()
    {
        return Subjects.All[Random.Shared.Next(Subjects.Count)];
    }

    public Teacher RestoreTeacher(TeacherRuleDto rule)
    {
        IQuestionRule questionRule = rule.RuleType switch
        {
            RuleType.Random =>
                new RandomQuestionRule(Random.Shared),

            RuleType.PreviousSubject
                when rule.SourceSubjectA.HasValue =>
                new PreviousSubjectQuestionRule(
                    rule.SourceSubjectA.Value),

            RuleType.Xor
                when rule.SourceSubjectA.HasValue &&
                     rule.SourceSubjectB.HasValue &&
                     rule.SourceSubjectA != rule.SourceSubjectB =>
                new XorQuestionRule(
                    rule.SourceSubjectA.Value,
                    rule.SourceSubjectB.Value),

            _ => throw new InvalidOperationException(
                "Некорректное правило преподавателя.")
        };

        return new Teacher(rule.Subject, questionRule);
    }
}