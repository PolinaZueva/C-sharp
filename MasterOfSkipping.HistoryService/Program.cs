using MasterOfSkipping;
using MasterOfSkipping.Persistence;
using Microsoft.EntityFrameworkCore;
using MasterOfSkipping.Messaging;

namespace MasterOfSkipping.HistoryService;

public class Program
{
    public static async Task Main(string[] args)
    {
        WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

        string connectionString =
            builder.Configuration.GetConnectionString("SimulationDatabase")
            ?? throw new InvalidOperationException(
                "Database connection string is missing.");

        builder.Services.AddDbContext<SimulationDbContext>(
            options => options.UseNpgsql(connectionString));

        builder.Services.AddScoped<HistoryRepository>();       
           
        builder.Services.AddRabbitMqConnection();
        builder.Services.AddSingleton<RabbitMqConsumer>();
        builder.Services.AddScoped<RabbitMqPublisher>();

        builder.Services.AddHostedService<LessonResultWorker>();

        WebApplication app = builder.Build();

        using (IServiceScope scope = app.Services.CreateScope())
        {
            SimulationDbContext dbContext =
                scope.ServiceProvider
                    .GetRequiredService<SimulationDbContext>();

            await dbContext.Database.MigrateAsync();
        }

        app.MapGet("/health", () => Results.Ok());

        app.MapPost("/semesters", async (  //эндпоинт создания семестра
            HistoryRepository repository,
            CancellationToken cancellationToken) =>
        {
            int semesterId =
                await repository.CreateSemesterAsync(cancellationToken);

            return Results.Created(
                $"/semesters/{semesterId}",
                new { semesterId });
        });

        app.MapGet(  //эндпоинт получения истории
            "/semesters/{semesterId:int}/days/{dayNumber:int}/subjects/{subject}",
            async (
                int semesterId,
                int dayNumber,
                Subject subject,
                HistoryRepository repository,
                CancellationToken cancellationToken) =>
        {
            if (semesterId <= 0 ||
                dayNumber < 0 ||
                !Enum.IsDefined(subject))
            {
                return Results.BadRequest();
            }

            bool? wasAsked =
                await repository.GetQuestionResultAsync(
                    semesterId,
                    dayNumber,
                    subject,
                    cancellationToken);

            if (wasAsked == null)
            {
                return Results.NotFound();
            }

            return Results.Ok(new
            {
                Subject = subject.ToString(),
                DayNumber = dayNumber,
                WasAsked = wasAsked.Value
            });
        });

        app.MapPost("/semesters/{semesterId:int}/days", async (
            int semesterId,
            SaveDayRequest request,
            HistoryRepository repository,
            CancellationToken cancellationToken) =>
        {
            if (request.DayNumber < 1 ||
                request.DayNumber > 100 ||
                request.TotalPleasure < 0)
            {
                return Results.BadRequest();
            }

            bool saved = await repository.SaveDayAsync(
                semesterId,
                request,
                cancellationToken);

            return saved
                ? Results.NoContent()
                : Results.Conflict();
        });

        app.MapGet("/semesters/unfinished", async (
            HistoryRepository repository,
            CancellationToken cancellationToken) =>
        {
            SemesterStateDto? semester =
                await repository.LoadUnfinishedAsync(cancellationToken);

            return semester == null
                ? Results.NotFound()
                : Results.Ok(semester);
        });

        app.MapGet("/semesters/{semesterId:int}/rules/{subject}", async (
            int semesterId,
            Subject subject,
            HistoryRepository repository,
            CancellationToken cancellationToken) =>
        {
            TeacherRuleDto? rule = await repository.GetRuleAsync(
                semesterId,
                subject,
                cancellationToken);

            return rule == null
                ? Results.NotFound()
                : Results.Ok(rule);
        });

        app.MapPut("/semesters/{semesterId:int}/rules/{subject}", async (
            int semesterId,
            Subject subject,
            TeacherRuleDto rule,
            HistoryRepository repository,
            CancellationToken cancellationToken) =>
        {
            if (subject != rule.Subject ||
                !Enum.IsDefined(subject) ||
                !Enum.IsDefined(rule.RuleType))
            {
                return Results.BadRequest();
            }

            TeacherRuleDto? savedRule = await repository.SaveRuleAsync(
                semesterId,
                rule,
                cancellationToken);

            return savedRule == null
                ? Results.NotFound()
                : Results.Ok(savedRule);
        });

        await app.RunAsync();
    }
}