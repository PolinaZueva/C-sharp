using System.Net;
using System.Net.Http;

namespace MasterOfSkipping.Resilience;

public static class HistoryRetry
{
    private static readonly TimeSpan RetryDelay =
        TimeSpan.FromSeconds(1);

    public static async Task<T> ExecuteAsync<T>(
        Func<CancellationToken, Task<T>> operation,
        CancellationToken cancellationToken)
    {
        while (true)
        {
            cancellationToken.ThrowIfCancellationRequested();

            try
            {
                return await operation(cancellationToken);
            }
            catch (HttpRequestException exception)
                when (IsTransient(exception))
            {
                Console.WriteLine(
                    $"History временно недоступен: {exception.Message}");
            }
            catch (OperationCanceledException)
                when (!cancellationToken.IsCancellationRequested)
            {
                Console.WriteLine(
                    "Превышено время ожидания ответа History.");
            }

            Console.WriteLine(
                "Повторная попытка через 1 секунду.");

            await Task.Delay(RetryDelay, cancellationToken);
        }
    }

    public static async Task ExecuteAsync(
        Func<CancellationToken, Task> operation,
        CancellationToken cancellationToken)
    {
        await ExecuteAsync<bool>(
            async token =>
            {
                await operation(token);

                return true;
            },
            cancellationToken);
    }

    private static bool IsTransient(HttpRequestException exception)
    {
        return exception.StatusCode == null ||
               exception.StatusCode == HttpStatusCode.RequestTimeout ||
               exception.StatusCode == HttpStatusCode.TooManyRequests ||
               exception.StatusCode == HttpStatusCode.InternalServerError ||
               exception.StatusCode == HttpStatusCode.BadGateway ||
               exception.StatusCode == HttpStatusCode.ServiceUnavailable ||
               exception.StatusCode == HttpStatusCode.GatewayTimeout;
    }
}