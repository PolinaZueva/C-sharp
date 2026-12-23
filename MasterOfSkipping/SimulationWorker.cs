using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace MasterOfSkipping;

public class SimulationWorker : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IHostApplicationLifetime _applicationLifetime;
    private readonly IConfiguration _configuration;

    private readonly SimulationStopRequest _stopRequest;

    public SimulationWorker(
        IServiceScopeFactory scopeFactory,
        IHostApplicationLifetime applicationLifetime,
        IConfiguration configuration,
        SimulationStopRequest stopRequest)
    {
        _scopeFactory = scopeFactory;
        _applicationLifetime = applicationLifetime;
        _configuration = configuration;
        _stopRequest = stopRequest;
    }

    protected override async Task ExecuteAsync(
        CancellationToken stoppingToken)
    {
        try
        {
            using IServiceScope scope = _scopeFactory.CreateScope();

            Student student =
                scope.ServiceProvider.GetRequiredService<Student>();

            ISkipStrategy strategy =
                scope.ServiceProvider.GetRequiredService<ISkipStrategy>();

            HistoryClient historyClient =
                scope.ServiceProvider.GetRequiredService<HistoryClient>();

            TeacherClient teacherClient =
                scope.ServiceProvider.GetRequiredService<TeacherClient>();

            DayCompletionChannel completionChannel =
                scope.ServiceProvider
                    .GetRequiredService<DayCompletionChannel>();

            SimulationStopRequest _stopRequest =
                scope.ServiceProvider
                    .GetRequiredService<SimulationStopRequest>();

            int semesterId;
            SemesterSimulator simulator;

            if (_configuration["SimulationMode"] == "resume")
            {
                SemesterStateDto? snapshot =
                    await historyClient.LoadUnfinishedAsync(stoppingToken);

                if (snapshot == null)
                {
                    Console.WriteLine("Незавершённых семестров нет.");
                    return;
                }

                semesterId = snapshot.SemesterId;

                student.Restore(snapshot.TotalPleasure, false);

                simulator = new SemesterSimulator(
                    semesterId,
                    student,
                    teacherClient,
                    strategy);

                simulator.RestoreHistory(snapshot.Days);

                Console.WriteLine($"Восстановлен семестр №{semesterId}");
                Console.WriteLine($"Завершено дней: {simulator.CompletedDays}");
                Console.WriteLine($"Накопленное удовольствие: {student.TotalPleasure}");
            }
            else
            {
                semesterId =
                    await historyClient.CreateSemesterAsync(stoppingToken);

                simulator = new SemesterSimulator(
                    semesterId,
                    student,
                    teacherClient,
                    strategy);

                Console.WriteLine($"Создан семестр №{semesterId}");
            }

            using CancellationTokenSource timerCancellation =
                CancellationTokenSource.CreateLinkedTokenSource(
                    stoppingToken,
                    _stopRequest.Token);

            using PeriodicTimer timer =
                new PeriodicTimer(TimeSpan.FromSeconds(5));

            while (await timer.WaitForNextTickAsync(timerCancellation.Token))
            {
                if (_stopRequest.IsRequested)
                {
                    break;
                }

                int dayNumber = simulator.CompletedDays + 1;

                await simulator.SimulateDayAsync(stoppingToken);

                Console.WriteLine(
                    $"Ожидание завершения дня {dayNumber} в History...");

                await completionChannel.WaitForDayAsync(
                    semesterId,
                    dayNumber,
                    stoppingToken);

                SaveDayRequest request = new SaveDayRequest(
                    dayNumber,
                    student.TotalPleasure,
                    student.IsExpelled);

                await historyClient.SaveDayAsync(
                    semesterId,
                    request,
                    stoppingToken);

                if (student.IsExpelled)
                {
                    Console.WriteLine($"Студент отчислен на дне {dayNumber}");
                    Console.WriteLine($"Общее удовольствие: {student.TotalPleasure}");
                    return;
                }

                int completedDays = simulator.CompletedDays;

                double averagePleasure =
                    (double)student.TotalPleasure / completedDays;

                Console.WriteLine($"День {completedDays}");
                Console.WriteLine($"Общее удовольствие: {student.TotalPleasure}");
                Console.WriteLine($"Среднее удовольствие за завершённый день: {averagePleasure:F2}");

                if (completedDays >= SemesterSimulator.SemesterDays)
                {
                    Console.WriteLine("Семестр завершён.");
                    return;
                }

                if (_stopRequest.IsRequested)
                {
                    Console.WriteLine(
                        "Текущий день сохранён. Симуляция остановлена.");

                    break;
                }
            }
        }
        catch (OperationCanceledException)
            when (stoppingToken.IsCancellationRequested ||
                _stopRequest.IsRequested)
        {
            Console.WriteLine("Симуляция остановлена.");
        }
        finally
        {
            _applicationLifetime.StopApplication();
        }
    }
}