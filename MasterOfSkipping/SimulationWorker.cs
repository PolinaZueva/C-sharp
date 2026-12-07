using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using MasterOfSkipping.Persistence;

namespace MasterOfSkipping;

public class SimulationWorker : BackgroundService
{
    private readonly Student _student;
    private readonly TeacherFactory _teacherFactory;
    private readonly ISkipStrategy _strategy;
    private readonly IHostApplicationLifetime _applicationLifetime;
    private readonly SemesterRepository _semesterRepository;
    private readonly IConfiguration _configuration;

    public SimulationWorker(
        Student student,
        TeacherFactory teacherFactory,
        ISkipStrategy strategy,
        IHostApplicationLifetime applicationLifetime,
        SemesterRepository semesterRepository,
        IConfiguration configuration)
    {
        _student = student;
        _teacherFactory = teacherFactory;
        _strategy = strategy;
        _applicationLifetime = applicationLifetime;
        _semesterRepository = semesterRepository;
        _configuration = configuration;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            int semesterId;
            SemesterSimulator simulator;

            if (_configuration["SimulationMode"] == "resume")
            {
                SemesterSnapshot? snapshot =
                    await _semesterRepository.LoadUnfinishedAsync(stoppingToken);

                if (snapshot == null)
                {
                    Console.WriteLine("Незавершённых семестров нет.");

                    _applicationLifetime.StopApplication();
                    return;
                }

                semesterId = snapshot.Id;

                _student.Restore(snapshot.TotalPleasure, false);

                simulator = new SemesterSimulator(_student, snapshot.Teachers, _strategy);

                simulator.RestoreHistory(snapshot.Days);

                Console.WriteLine($"Восстановлен семестр №{semesterId}");

                Console.WriteLine($"Завершено дней: {simulator.CompletedDays}");

                Console.WriteLine($"Накопленное удовольствие: {_student.TotalPleasure}");
            }
            else
            {
                Teacher[] teachers = _teacherFactory.CreateTeachers();

                semesterId =
                    await _semesterRepository.CreateAsync(teachers, stoppingToken);

                simulator = new SemesterSimulator(_student, teachers, _strategy);

                Console.WriteLine($"Создан семестр №{semesterId}");
            }
            
            using PeriodicTimer timer = new PeriodicTimer(TimeSpan.FromSeconds(5));

            while (await timer.WaitForNextTickAsync(stoppingToken))
            {
                int dayNumber = simulator.CompletedDays + 1;

                IReadOnlyList<LessonResult> lessons = simulator.SimulateDay();

                await _semesterRepository.SaveDayAsync(
                    semesterId, dayNumber, _student, lessons, CancellationToken.None);

                if (_student.IsExpelled)
                {
                    Console.WriteLine($"Студент отчислен на дне {dayNumber}");
                    Console.WriteLine($"Общее удовольствие: {_student.TotalPleasure}");
                    _applicationLifetime.StopApplication();
                    return;
                }

                int completedDays = simulator.CompletedDays;
                double averagePleasure = (double)_student.TotalPleasure / completedDays;

                Console.WriteLine($"День {completedDays}");
                Console.WriteLine($"Общее удовольствие: {_student.TotalPleasure}");
                Console.WriteLine($"Среднее удовольствие за завершённый день: {averagePleasure:F2}");

                if (completedDays >= SemesterSimulator.SemesterDays)
                {
                    Console.WriteLine("Семестр завершён.");

                    _applicationLifetime.StopApplication();
                    return;
                }
            }
        }
        catch (OperationCanceledException)
            when (stoppingToken.IsCancellationRequested)
        {
            
        }
    }
}
