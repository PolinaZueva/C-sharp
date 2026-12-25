using System.Threading;
using System.Threading.Channels;
using System.Threading.Tasks;

namespace MasterOfSkipping;

public sealed class DayCompletionChannel
{
    private readonly Channel<DayCompletedMessage> _channel =
        Channel.CreateUnbounded<DayCompletedMessage>();

    public async Task NotifyAsync(
        DayCompletedMessage message,
        CancellationToken cancellationToken)
    {
        await _channel.Writer.WriteAsync(
            message,
            cancellationToken);
    }

    public async Task WaitForDayAsync(
        int semesterId,
        int dayNumber,
        CancellationToken cancellationToken)
    {
        while (true)
        {
            DayCompletedMessage message =
                await _channel.Reader.ReadAsync(cancellationToken);

            if (message.SemesterId == semesterId &&
                message.DayNumber == dayNumber)
            {
                return;
            }
        }
    }
}