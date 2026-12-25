using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using System.Text.Json;

namespace MasterOfSkipping.Messaging;

public sealed class RabbitMqConsumer
{
    private readonly RabbitMqConnection _connection;

    public RabbitMqConsumer(RabbitMqConnection connection)
    {
        _connection = connection;
    }

    public async Task ConsumeAsync<T>(
        string queueName,
        Func<T, CancellationToken, Task> handler,
        CancellationToken cancellationToken)
    {
        IConnection connection =
            await _connection.GetConnectionAsync(cancellationToken);

        await using IChannel channel =
            await connection.CreateChannelAsync(
                cancellationToken: cancellationToken);

        await channel.QueueDeclareAsync(
            queue: queueName,
            durable: true,
            exclusive: false,
            autoDelete: false,
            cancellationToken: cancellationToken);

        await channel.BasicQosAsync(
            prefetchSize: 0,
            prefetchCount: 1,
            global: false,
            cancellationToken: cancellationToken);

        AsyncEventingBasicConsumer consumer =
            new AsyncEventingBasicConsumer(channel);

        consumer.ReceivedAsync += async (_, eventArgs) =>
        {
            T message;

            try
            {
                message = JsonSerializer.Deserialize<T>(
                    eventArgs.Body.Span)
                    ?? throw new JsonException(
                        "Получено пустое сообщение.");
            }
            catch (JsonException exception)
            {
                Console.Error.WriteLine(exception.Message);

                await channel.BasicRejectAsync(
                    deliveryTag: eventArgs.DeliveryTag,
                    requeue: false,
                    cancellationToken: cancellationToken);

                return;
            }

            try
            {
                await handler(message, cancellationToken);
            }
            catch (OperationCanceledException)
                when (cancellationToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception exception)
            {
                Console.Error.WriteLine(exception.Message);

                await Task.Delay(1000, cancellationToken);

                await channel.BasicNackAsync(
                    deliveryTag: eventArgs.DeliveryTag,
                    multiple: false,
                    requeue: true,
                    cancellationToken: cancellationToken);

                return;
            }

            await channel.BasicAckAsync(
                deliveryTag: eventArgs.DeliveryTag,
                multiple: false,
                cancellationToken: cancellationToken);
        };

        await channel.BasicConsumeAsync(
            queue: queueName,
            autoAck: false,
            consumer: consumer,
            cancellationToken: cancellationToken);

        await Task.Delay(Timeout.Infinite, cancellationToken);
    }
}