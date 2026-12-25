using System;
using System.Threading;
using System.Threading.Tasks;
using MasterOfSkipping.Messaging;
using Microsoft.Extensions.Hosting;

namespace MasterOfSkipping;

public sealed class DayCompletedWorker : BackgroundService
{
    private readonly RabbitMqConsumer _consumer;
    private readonly DayCompletionChannel _completionChannel;

    public DayCompletedWorker(
        RabbitMqConsumer consumer,
        DayCompletionChannel completionChannel)
    {
        _consumer = consumer;
        _completionChannel = completionChannel;
    }

    protected override async Task ExecuteAsync(
        CancellationToken stoppingToken)
    {
        await _consumer.ConsumeAsync<DayCompletedMessage>(
            QueueNames.DayCompleted,
            HandleDayCompletedAsync,
            stoppingToken);
    }

    private async Task HandleDayCompletedAsync(
        DayCompletedMessage message,
        CancellationToken cancellationToken)
    {
        Console.WriteLine(
            $"Получено уведомление: семестр {message.SemesterId}, " +
            $"день {message.DayNumber} завершён.");

        await _completionChannel.NotifyAsync(
            message,
            cancellationToken);
    }
}