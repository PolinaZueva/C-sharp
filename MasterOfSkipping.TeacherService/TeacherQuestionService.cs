using MasterOfSkipping.Messaging;

namespace MasterOfSkipping.TeacherService;

public class TeacherQuestionService
{
    private readonly HistoryClient _historyClient;
    private readonly TeacherFactory _teacherFactory;
    private readonly RabbitMqPublisher _publisher;

    public TeacherQuestionService(
        HistoryClient historyClient,
        TeacherFactory teacherFactory,
        RabbitMqPublisher publisher)
    {
        _historyClient = historyClient;
        _teacherFactory = teacherFactory;
        _publisher = publisher;
    }

    public async Task<bool> AskAsync(
        Subject subject,
        AskRequest request,
        CancellationToken cancellationToken)
    {
        TeacherRuleDto? rule = await _historyClient.GetRuleAsync(
            request.SemesterId,
            subject,
            cancellationToken);

        if (rule == null)
        {
            rule = _teacherFactory.CreateRule(subject);

            rule = await _historyClient.SaveRuleAsync(
                request.SemesterId,
                rule,
                cancellationToken);
        }

        Teacher teacher = _teacherFactory.RestoreTeacher(rule);

        bool[] yesterday = new bool[Subjects.Count];

        if (rule.SourceSubjectA is Subject subjectA)
        {
            yesterday[(int)subjectA] =
                await _historyClient.GetQuestionResultAsync(
                    request.SemesterId,
                    request.DayNumber - 1,
                    subjectA,
                    cancellationToken);
        }

        if (rule.SourceSubjectB is Subject subjectB)
        {
            yesterday[(int)subjectB] =
                await _historyClient.GetQuestionResultAsync(
                    request.SemesterId,
                    request.DayNumber - 1,
                    subjectB,
                    cancellationToken);
        }

        DayResults dayResults = new DayResults(yesterday);

        bool wasAsked = teacher.AskQuestion(dayResults);

        LessonResult lesson = new LessonResult(
            subject,
            request.Attended,
            wasAsked);

        LessonResultMessage message = new LessonResultMessage(
            request.SemesterId,
            request.DayNumber,
            lesson);

        await _publisher.PublishAsync(
            QueueNames.LessonResults,
            message,
            cancellationToken);

        return wasAsked;
    }
}