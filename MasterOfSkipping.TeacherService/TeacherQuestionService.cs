using MasterOfSkipping.Messaging;
using MasterOfSkipping.Resilience;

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
        TeacherRuleDto? rule = await HistoryRetry.ExecuteAsync(
            token => _historyClient.GetRuleAsync(
                request.SemesterId,
                subject,
                token),
            cancellationToken);

        if (rule == null)
        {
            TeacherRuleDto newRule =
                _teacherFactory.CreateRule(subject);

            rule = await HistoryRetry.ExecuteAsync(
                token => _historyClient.SaveRuleAsync(
                    request.SemesterId,
                    newRule,
                    token),
                cancellationToken);
        }

        Teacher teacher = _teacherFactory.RestoreTeacher(rule);

        bool[] yesterday = new bool[Subjects.Count];

        if (rule.SourceSubjectA is Subject subjectA)
        {
            yesterday[(int)subjectA] =
                await HistoryRetry.ExecuteAsync(
                    token => _historyClient.GetQuestionResultAsync(
                        request.SemesterId,
                        request.DayNumber - 1,
                        subjectA,
                        token),
                    cancellationToken);
        }

        if (rule.SourceSubjectB is Subject subjectB)
        {
            yesterday[(int)subjectB] =
                await HistoryRetry.ExecuteAsync(
                    token => _historyClient.GetQuestionResultAsync(
                        request.SemesterId,
                        request.DayNumber - 1,
                        subjectB,
                        token),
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