using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace MasterOfSkipping.Messaging;

public static class RabbitMqServiceExtensions
{
    public static IServiceCollection AddRabbitMqConnection(
        this IServiceCollection services)
    {
        services.AddSingleton<RabbitMqConnection>(provider =>
        {
            IConfiguration configuration =
                provider.GetRequiredService<IConfiguration>();

            string hostName = configuration["RabbitMQ:HostName"]
                ?? throw new InvalidOperationException(
                    "Не указан адрес RabbitMQ.");

            string userName = configuration["RabbitMQ:UserName"]
                ?? throw new InvalidOperationException(
                    "Не указано имя пользователя RabbitMQ.");

            string password = configuration["RabbitMQ:Password"]
                ?? throw new InvalidOperationException(
                    "Не указан пароль RabbitMQ.");

            return new RabbitMqConnection(
                hostName,
                userName,
                password);
        });

        return services;
    }
}