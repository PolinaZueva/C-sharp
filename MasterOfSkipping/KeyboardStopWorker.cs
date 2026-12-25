using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Hosting;

namespace MasterOfSkipping;

public class KeyboardStopWorker : BackgroundService
{
    private readonly SimulationStopRequest _stopRequest;

    public KeyboardStopWorker(SimulationStopRequest stopRequest)
    {
        _stopRequest = stopRequest;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (Console.IsInputRedirected)
        {
            return;
        }

        Console.WriteLine("Нажмите Q для остановки.");

        using PeriodicTimer timer = new PeriodicTimer(TimeSpan.FromMilliseconds(100));

        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            if (Console.KeyAvailable && Console.ReadKey(intercept: true).Key == ConsoleKey.Q)
            {
                Console.WriteLine(
                    "Запрошена остановка симуляции.");

                _stopRequest.RequestStop();

                return;
            }
        }
    }
}
