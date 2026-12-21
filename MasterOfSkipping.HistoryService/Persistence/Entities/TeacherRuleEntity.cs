namespace MasterOfSkipping.Persistence.Entities;

public class TeacherRuleEntity
{
    public int Id { get; set; }

    public int SemesterId { get; set; }

    public Subject Subject { get; set; }

    public RuleType RuleType { get; set; }

    public Subject? SourceSubjectA { get; set; }

    public Subject? SourceSubjectB { get; set; }

    public SemesterEntity Semester { get; set; } = null!;
}