using MasterOfSkipping.Messaging;

namespace MasterOfSkipping.TeacherService;

public class Program
{
    public static async Task Main(string[] args)
    {
        WebApplicationBuilder builder =
            WebApplication.CreateBuilder(args);

        string? subjectName =
            builder.Configuration["Teacher:Subject"];

        if (!Enum.TryParse<Subject>(subjectName, true, out Subject subject)
            || !Enum.IsDefined(subject))
        {
            throw new InvalidOperationException(
                "Не указан предмет преподавателя.");
        }

        string historyUrl =
            builder.Configuration["History:BaseUrl"]
            ?? throw new InvalidOperationException(
                "Не указан адрес сервиса Истории.");

        builder.Services.AddHttpClient<HistoryClient>(client =>
        {
            client.BaseAddress = new Uri(historyUrl);
        });

        builder.Services.AddRabbitMqConnection();
        builder.Services.AddScoped<RabbitMqPublisher>();

        builder.Services.AddScoped<TeacherFactory>();
        builder.Services.AddScoped<TeacherQuestionService>();

        WebApplication app = builder.Build();

        app.MapGet("/health", () => Results.Ok());

        app.MapPost("/ask", async (
            AskRequest request,
            TeacherQuestionService service,
            CancellationToken cancellationToken) =>
        {
            if (request.SemesterId <= 0 ||
                request.DayNumber < 1 ||
                request.DayNumber > 100)
            {
                return Results.BadRequest();
            }

            bool wasAsked = await service.AskAsync(
                subject,
                request,
                cancellationToken);

            return Results.Ok(
                new AskResponse(subject.ToString(), wasAsked));
        });

        await app.RunAsync();
    }
}