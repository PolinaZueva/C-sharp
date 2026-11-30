using System;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace MasterOfSkipping;

public class Program
{
    public static async Task Main(string[] args)
    {
        HostApplicationBuilder builder =
            Host.CreateApplicationBuilder(args);

        builder.Services.AddSingleton<Random>();
        builder.Services.AddSingleton<Student>();
        builder.Services.AddSingleton<TeacherFactory>();
        builder.Services.AddSingleton<Teacher[]>(services =>
            services.GetRequiredService<TeacherFactory>().CreateTeachers());
        builder.Services.AddSingleton<ISkipStrategy, Strategy>();
        builder.Services.AddSingleton<SemesterSimulator>();

        builder.Services.AddHostedService<SimulationWorker>();
        builder.Services.AddHostedService<KeyboardStopWorker>();

        IHost host = builder.Build();

        await host.RunAsync();
    }
}
