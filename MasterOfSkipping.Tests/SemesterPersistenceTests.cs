using MasterOfSkipping.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Npgsql;

namespace MasterOfSkipping.Tests;

/*
проверяем, что состояние симуляции на день d после сохранения в БД
и восстановления совпадает с исходным состоянием;

поэтому создаём две симуляции: исходную и восстановленную. 
Сравниваем их состояние и проверяем, что при одинаковых условиях 
следующий день проходит одинаково.
*/

public class SemesterPersistenceTests
{
    [Theory]
    [InlineData(1)]
    [InlineData(3)]
    public async Task RestoresSimulationStateAfterDay(int day)
    {
        string connectionString =
            Environment.GetEnvironmentVariable("MASTER_OF_SKIPPING_TEST_POSTGRES")
            ?? throw new InvalidOperationException(
                "Set MASTER_OF_SKIPPING_TEST_POSTGRES to a PostgreSQL connection string with permission to create databases.");

        NpgsqlConnectionStringBuilder testConnection = new NpgsqlConnectionStringBuilder(connectionString)
        {
            Database = $"master_of_skipping_tests_{Guid.NewGuid():N}",
            Pooling = false
        };

        HostApplicationBuilder builder = Host.CreateApplicationBuilder();
        builder.Logging.ClearProviders();
        builder.Configuration["SimulationMode"] = "resume";
        builder.Services.AddDbContextFactory<SimulationDbContext>(
            options => options.UseNpgsql(testConnection.ConnectionString));

        using IHost host = builder.Build();
        IDbContextFactory<SimulationDbContext> factory =
            host.Services.GetRequiredService<IDbContextFactory<SimulationDbContext>>();
        await using SimulationDbContext database = factory.CreateDbContext();

        try
        {
            await database.Database.MigrateAsync();
            await VerifyRestoredState(factory, host, builder, day);
        }
        finally
        {
            await database.Database.EnsureDeletedAsync();
        }
    }

    private static async Task VerifyRestoredState(
        IDbContextFactory<SimulationDbContext> factory,
        IHost host,
        HostApplicationBuilder builder,
        int day)
    {
        // Arrange
        CancellationToken cancellationToken = CancellationToken.None;
        int[] simulationAnswers = [1, 0, 1, 1];
        SequenceRandom originalRandom = new SequenceRandom(simulationAnswers);
        Teacher[] teachers = CreateTeachers(originalRandom);
        bool[] attendance = Subjects.All.Select(subject => subject != Subject.English).ToArray();
        FixedSkipStrategy strategy = new FixedSkipStrategy(attendance);
        Student originalStudent = new Student();
        SemesterSimulator original = new SemesterSimulator(originalStudent, teachers, strategy);
        SemesterRepository writer = new SemesterRepository(factory, originalRandom);
        int semesterId = await writer.CreateAsync(teachers, cancellationToken);
        List<LessonResult[]> originalDays = new List<LessonResult[]>();

        for (int dayNumber = 1; dayNumber <= day; dayNumber++)
        {
            LessonResult[] lessons = original.SimulateDay().ToArray();
            originalDays.Add(lessons);
            await writer.SaveDayAsync(semesterId, dayNumber, originalStudent, lessons, cancellationToken);
        }

        Student restoredStudent = new Student();
        using CancellationTokenSource stop = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        HistoryCheckingStrategy resumedStrategy = new HistoryCheckingStrategy(strategy, (nextDay, history) =>
        {
            // Проверяем состояние до симуляции следующего дня.
            Assert.Equal(original.CompletedDays + 1, nextDay);
            Assert.Equal(originalStudent.TotalPleasure, restoredStudent.TotalPleasure);
            Assert.Equal(originalStudent.IsExpelled, restoredStudent.IsExpelled);

            for (int index = 0; index < originalDays.Count; index++)
            {
                foreach (LessonResult lesson in originalDays[index])
                {
                    Assert.Equal(lesson.Attended, history.Attended(index + 1, lesson.Subject));
                    Assert.Equal(lesson.Attended ? lesson.WasAsked : (bool?)null,
                        history.WasAsked(index + 1, lesson.Subject));
                }
            }

            stop.Cancel();
        });

        SemesterRepository ruleReader = new SemesterRepository(factory, new SequenceRandom(0, 1));
        SemesterRepository reader = new SemesterRepository(factory, new SequenceRandom(simulationAnswers[day]));
        using SimulationWorker worker = new SimulationWorker(
            restoredStudent,
            new TeacherFactory(new Random()),
            resumedStrategy,
            host.Services.GetRequiredService<IHostApplicationLifetime>(),
            reader,
            builder.Configuration);

        // Act
        SemesterSnapshot? snapshot = await ruleReader.LoadUnfinishedAsync(cancellationToken);
        TextWriter originalOutput = Console.Out;

        try
        {
            Console.SetOut(TextWriter.Null);

            await worker.StartAsync(stop.Token);
            await worker.ExecuteTask!.WaitAsync(TimeSpan.FromSeconds(35));
        }
        finally
        {
            Console.SetOut(originalOutput);
        }
        SemesterSnapshot? resumed = await reader.LoadUnfinishedAsync(cancellationToken);

        // Assert
        Assert.NotNull(snapshot);
        Assert.Equal(semesterId, snapshot.Id);
        Assert.Equal(originalStudent.TotalPleasure, snapshot.TotalPleasure);
        Assert.Equal(original.CompletedDays, snapshot.Days.Count);
        for (int index = 0; index < originalDays.Count; index++)
        {
            Assert.Equal(originalDays[index], snapshot.Days[index]);
        }

        VerifyTeacherRules(CreateTeachers(new SequenceRandom(0, 1)), snapshot.Teachers);

        LessonResult[] expectedNextDay = original.SimulateDay().ToArray();
        Assert.NotNull(resumed);
        Assert.Equal(semesterId, resumed.Id);
        Assert.Equal(original.CompletedDays, resumed.Days.Count);
        Assert.Equal(expectedNextDay, resumed.Days[^1]);
        Assert.Equal(originalStudent.TotalPleasure, resumed.TotalPleasure);
    }

    private static Teacher[] CreateTeachers(Random random)
    {
        return
        [
            new Teacher(Subject.Calculus, new RandomQuestionRule(random)),
            new Teacher(Subject.LinearAlgebra, new PreviousSubjectQuestionRule(Subject.Calculus)),
            new Teacher(Subject.DiscreteMath, new XorQuestionRule(Subject.Calculus, Subject.LinearAlgebra)),
            new Teacher(Subject.Programming, new PreviousSubjectQuestionRule(Subject.DiscreteMath)),
            new Teacher(Subject.Physics, new XorQuestionRule(Subject.LinearAlgebra, Subject.Programming)),
            new Teacher(Subject.English, new PreviousSubjectQuestionRule(Subject.English))
        ];
    }

    private static void VerifyTeacherRules(Teacher[] original, Teacher[] restored)
    {
        Assert.Equal(original.Select(teacher => teacher.Subject), restored.Select(teacher => teacher.Subject));

        DayResults noQuestions = new DayResults(new bool[Subjects.Count]);
        Assert.Equal(original[0].AskQuestion(noQuestions), restored[0].AskQuestion(noQuestions));
        Assert.Equal(original[0].AskQuestion(noQuestions), restored[0].AskQuestion(noQuestions));

        foreach (Subject askedSubject in Subjects.All)
        {
            bool[] questions = Subjects.All.Select(subject => subject == askedSubject).ToArray();
            DayResults yesterday = new DayResults(questions);

            for (int index = 1; index < original.Length; index++)
            {
                Assert.Equal(original[index].AskQuestion(yesterday), restored[index].AskQuestion(yesterday));
            }
        }
    }

    private class HistoryCheckingStrategy(
        FixedSkipStrategy strategy,
        Action<int, IReadOnlyStudentHistory> checkHistory) : ISkipStrategy
    {
        public string Name => strategy.Name;

        public bool[] DecideDay(int day, IReadOnlyStudentHistory history)
        {
            checkHistory(day, history);
            return strategy.DecideDay(day, history);
        }
    }
}
