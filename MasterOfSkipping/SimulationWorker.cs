using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Hosting;

namespace MasterOfSkipping;

public class SimulationWorker : BackgroundService
{
    private readonly SemesterSimulator _simulator;
    private readonly Student _student;
    private readonly IHostApplicationLifetime _applicationLifetime;

    public SimulationWorker(
        SemesterSimulator simulator,
        Student student,
        IHostApplicationLifetime applicationLifetime)
    {
        _simulator = simulator;
        _student = student;
        _applicationLifetime = applicationLifetime;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using PeriodicTimer timer =
            new PeriodicTimer(TimeSpan.FromSeconds(5));

        try
        {
            while (await timer.WaitForNextTickAsync(stoppingToken))
            {
                _simulator.SimulateDay();

                if (_student.IsExpelled)
                {
                    Console.WriteLine($"Студент отчислен на дне {_simulator.CompletedDays + 1}");
                    Console.WriteLine($"Общее удовольствие: {_student.TotalPleasure}");
                    _applicationLifetime.StopApplication();
                    return;
                }

                int completedDays = _simulator.CompletedDays;
                double averagePleasure = (double)_student.TotalPleasure / completedDays;

                Console.WriteLine($"День {completedDays}");
                Console.WriteLine($"Общее удовольствие: {_student.TotalPleasure}");
                Console.WriteLine($"Среднее удовольствие за завершённый день: {averagePleasure:F2}");
            }
        }
        catch (OperationCanceledException)
            when (stoppingToken.IsCancellationRequested)
        {
            
        }
    }
}
