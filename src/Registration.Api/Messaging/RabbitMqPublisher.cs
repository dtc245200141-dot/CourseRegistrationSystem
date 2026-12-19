
using System.Text;
using System.Text.Json;
using Messaging.Contracts;
using RabbitMQ.Client;

namespace Registration.Api.Messaging;

public class RabbitMqPublisher
{
    private readonly IConfiguration _configuration;
    private readonly ILogger<RabbitMqPublisher> _logger;

    public RabbitMqPublisher(
        IConfiguration configuration,
        ILogger<RabbitMqPublisher> logger)
    {
        _configuration = configuration;
        _logger = logger;
    }

    public async Task<bool> PublishAsync(RegistrationEvent message)
    {
        try
        {
            var section = _configuration.GetSection("RabbitMQ");

            var factory = new ConnectionFactory
            {
                HostName = section["HostName"] ?? "localhost",
                Port = section.GetValue<int>("Port", 5672),
                UserName = section["UserName"] ?? "guest",
                Password = section["Password"] ?? "guest"
            };

            var queueName = section["QueueName"]
                ?? "registration.events.queue";

            await using var connection =
                await factory.CreateConnectionAsync();

            await using var channel =
                await connection.CreateChannelAsync();

            await channel.QueueDeclareAsync(
                queue: queueName,
                durable: true,
                exclusive: false,
                autoDelete: false,
                arguments: null
            );

            var json = JsonSerializer.Serialize(message);
            var body = Encoding.UTF8.GetBytes(json);

            var properties = new BasicProperties
            {
                Persistent = true,
                ContentType = "application/json"
            };

            await channel.BasicPublishAsync(
                exchange: "",
                routingKey: queueName,
                mandatory: false,
                basicProperties: properties,
                body: body
            );

            _logger.LogInformation(
                "Da gui thong diep {EventType} cho RegistrationId {RegistrationId}",
                message.EventType,
                message.RegistrationId
            );

            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Khong the gui thong diep {EventType} cho RegistrationId {RegistrationId}",
                message.EventType,
                message.RegistrationId
            );

            return false;
        }
    }
}
