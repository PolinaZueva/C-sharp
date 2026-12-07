using System;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using MasterOfSkipping.Persistence;

namespace MasterOfSkipping;

public class Program
{
    public static async Task Main(string[] args)
    {
        HostApplicationBuilder builder =
            Host.CreateApplicationBuilder(args);

        builder.Logging.AddFilter("Microsoft", LogLevel.Warning);

        builder.Configuration.AddUserSecrets<SimulationDbContext>();

        string connectionString =
            builder.Configuration.GetConnectionString("SimulationDatabase")
            ?? throw new InvalidOperationException("Database connection string is missing.");  //получение строки подключения к БД

        builder.Services.AddDbContextFactory<SimulationDbContext>(
            options => options.UseNpgsql(connectionString));

        builder.Services.AddSingleton<SemesterRepository>();

        builder.Services.AddSingleton<Random>();
        builder.Services.AddSingleton<Student>();
        builder.Services.AddSingleton<TeacherFactory>();
        builder.Services.AddSingleton<ISkipStrategy, Strategy>();

        builder.Services.AddHostedService<SimulationWorker>();
        builder.Services.AddHostedService<KeyboardStopWorker>();

        IHost host = builder.Build();

        Console.WriteLine("Выберите режим запуска:");
        Console.WriteLine("1. Начать новый семестр");
        Console.WriteLine("2. Продолжить незавершённый семестр");
        Console.Write("Ваш выбор: ");

        string? choice = Console.ReadLine();

        if (choice != "1" && choice != "2")
        {   
            Console.WriteLine("Некорректный выбор.");
            host.Dispose();
            return;
        }

        builder.Configuration["SimulationMode"] =
            choice == "2" ? "resume" : "new";

        await host.RunAsync();
    }
}
