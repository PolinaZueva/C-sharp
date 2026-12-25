using MasterOfSkipping.Messaging;
using MasterOfSkipping.Persistence;

namespace MasterOfSkipping.HistoryService;

public sealed class LessonResultWorker : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly RabbitMqConsumer _consumer;

    public LessonResultWorker(
        IServiceScopeFactory scopeFactory,
        RabbitMqConsumer consumer)
    {
        _scopeFactory = scopeFactory;
        _consumer = consumer;
    }

    protected override async Task ExecuteAsync(
        CancellationToken stoppingToken)
    {
        await _consumer.ConsumeAsync<LessonResultMessage>(
            QueueNames.LessonResults,
            HandleLessonAsync,
            stoppingToken);
    }

    private async Task HandleLessonAsync(
        LessonResultMessage message,
        CancellationToken cancellationToken)
    {
        using IServiceScope scope = _scopeFactory.CreateScope();

        HistoryRepository repository =
            scope.ServiceProvider
                .GetRequiredService<HistoryRepository>();

        await repository.SaveLessonAsync(
            message,
            cancellationToken);

        Console.WriteLine(
            $"Сохранён результат: семестр {message.SemesterId}, " +
            $"день {message.DayNumber}, " +
            $"предмет {message.Lesson.Subject}.");

        bool isCompleted = await repository.IsDayCompletedAsync(
            message.SemesterId,
            message.DayNumber,
            cancellationToken);

        if (isCompleted)
        {
            RabbitMqPublisher publisher =
                scope.ServiceProvider
                    .GetRequiredService<RabbitMqPublisher>();

            DayCompletedMessage completedMessage =
                new DayCompletedMessage(
                    message.SemesterId,
                    message.DayNumber);

            await publisher.PublishAsync(
                QueueNames.DayCompleted,
                completedMessage,
                cancellationToken);

            Console.WriteLine(
                $"Семестр {message.SemesterId}. " +
                $"День {message.DayNumber} завершён.");
        }
    }
}