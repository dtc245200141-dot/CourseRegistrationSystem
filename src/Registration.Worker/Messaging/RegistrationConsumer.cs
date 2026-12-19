
using System.Text;
using System.Text.Json;
using Messaging.Contracts;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace Registration.Worker.Messaging;

public class RegistrationConsumer : BackgroundService
{
    private readonly IConfiguration _configuration;
    private readonly ILogger<RegistrationConsumer> _logger;

    private IConnection? _connection;
    private IChannel? _channel;

    public RegistrationConsumer(
        IConfiguration configuration,
        ILogger<RegistrationConsumer> logger)
    {
        _configuration = configuration;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(
        CancellationToken stoppingToken)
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

            _connection =
                await factory.CreateConnectionAsync(stoppingToken);

            _channel =
                await _connection.CreateChannelAsync(
                    cancellationToken: stoppingToken);

            await _channel.QueueDeclareAsync(
                queue: queueName,
                durable: true,
                exclusive: false,
                autoDelete: false,
                arguments: null,
                cancellationToken: stoppingToken
            );

            await _channel.BasicQosAsync(
                prefetchSize: 0,
                prefetchCount: 1,
                global: false,
                cancellationToken: stoppingToken
            );

            var consumer = new AsyncEventingBasicConsumer(_channel);

            consumer.ReceivedAsync += async (_, eventArgs) =>
            {
                try
                {
                    var body = eventArgs.Body.ToArray();
                    var json = Encoding.UTF8.GetString(body);

                    var message =
                        JsonSerializer.Deserialize<RegistrationEvent>(json);

                    if (message is null)
                    {
                        throw new InvalidOperationException(
                            "Thong diep khong hop le.");
                    }

                    _logger.LogInformation(
                        "Nhan thong diep: EventType={EventType}, RegistrationId={RegistrationId}, StudentId={StudentId}, CourseId={CourseId}, OccurredAtUtc={OccurredAtUtc}",
                        message.EventType,
                        message.RegistrationId,
                        message.StudentId,
                        message.CourseId,
                        message.OccurredAtUtc
                    );

                    _logger.LogInformation(
                        "Xu ly thong diep {EventType} thanh cong.",
                        message.EventType
                    );

                    await _channel.BasicAckAsync(
                        eventArgs.DeliveryTag,
                        multiple: false,
                        cancellationToken: stoppingToken
                    );
                }
                catch (Exception ex)
                {
                    _logger.LogError(
                        ex,
                        "Loi khi xu ly thong diep RabbitMQ."
                    );

                    await _channel.BasicNackAsync(
                        eventArgs.DeliveryTag,
                        multiple: false,
                        requeue: false,
                        cancellationToken: stoppingToken
                    );
                }
            };

            await _channel.BasicConsumeAsync(
                queue: queueName,
                autoAck: false,
                consumer: consumer,
                cancellationToken: stoppingToken
            );

            _logger.LogInformation(
                "Registration.Worker dang lang nghe queue {QueueName}.",
                queueName
            );

            await Task.Delay(
                Timeout.Infinite,
                stoppingToken
            );
        }
        catch (OperationCanceledException)
            when (stoppingToken.IsCancellationRequested)
        {
            _logger.LogInformation(
                "Registration.Worker dang dung."
            );
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Registration.Worker khong the ket noi RabbitMQ."
            );

            throw;
        }
    }

    public override async Task StopAsync(
        CancellationToken cancellationToken)
    {
        if (_channel is not null)
        {
            await _channel.DisposeAsync();
        }

        if (_connection is not null)
        {
            await _connection.DisposeAsync();
        }

        await base.StopAsync(cancellationToken);
    }
}
