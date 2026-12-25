namespace MasterOfSkipping;

public record AskRequest(
    int SemesterId,
    int DayNumber,
    bool Attended);

public record AskResponse(
    string Subject,
    bool WasAsked);

public record QuestionResultDto(
    string Subject,
    int DayNumber,
    bool WasAsked);