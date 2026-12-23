using System;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using MasterOfSkipping.Messaging;
using System.Threading;

namespace MasterOfSkipping;

public class Program
{
    public static async Task Main(string[] args)
    {
        HostApplicationBuilder builder =
            Host.CreateApplicationBuilder(args);

        builder.Logging.AddFilter("Microsoft", LogLevel.Warning);
        builder.Logging.AddFilter("System.Net.Http", LogLevel.Warning);

        string historyUrl =
            builder.Configuration["History:BaseUrl"]
            ?? throw new InvalidOperationException(
                "Не указан адрес сервиса Истории.");

        builder.Services.AddHttpClient("History", client =>
        {
            client.BaseAddress = new Uri(historyUrl);
            client.Timeout = TimeSpan.FromSeconds(10);
        });

        builder.Services.AddHttpClient("Teacher", client =>
        {
            client.Timeout = Timeout.InfiniteTimeSpan;
        });

        builder.Services.AddScoped<Student>();
        builder.Services.AddScoped<ISkipStrategy, Strategy>();
        builder.Services.AddScoped<HistoryClient>();
        builder.Services.AddScoped<TeacherClient>();

        builder.Services.AddRabbitMqConnection();
        builder.Services.AddSingleton<RabbitMqConsumer>();
        builder.Services.AddSingleton<DayCompletionChannel>();

        builder.Services.AddSingleton<SimulationStopRequest>();

        builder.Services.AddHostedService<DayCompletedWorker>();
        builder.Services.AddHostedService<SimulationWorker>();
        builder.Services.AddHostedService<KeyboardStopWorker>();

        Console.WriteLine("Выберите режим запуска:");
        Console.WriteLine("1. Начать новый семестр");
        Console.WriteLine("2. Продолжить незавершённый семестр");
        Console.Write("Ваш выбор: ");

        string? choice = Console.ReadLine();

        if (choice != "1" && choice != "2")
        {
            Console.WriteLine("Некорректный выбор.");
            return;
        }

        builder.Configuration["SimulationMode"] =
            choice == "2" ? "resume" : "new";

        using IHost host = builder.Build();

        await host.RunAsync();
    }
}