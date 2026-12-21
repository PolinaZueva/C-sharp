namespace MasterOfSkipping;

public record SaveDayRequest(
    int DayNumber,
    int TotalPleasure,
    bool IsExpelled,
    LessonResult[] Lessons);

public record SemesterStateDto(
    int SemesterId,
    int TotalPleasure,
    LessonResult[][] Days);

public record TeacherRuleDto(
    Subject Subject,
    RuleType RuleType,
    Subject? SourceSubjectA,
    Subject? SourceSubjectB);

public record CreateSemesterResponse(int SemesterId);