using Registration.Worker.Messaging;

var builder = Host.CreateApplicationBuilder(args);

builder.Services.AddHostedService<RegistrationConsumer>();

var host = builder.Build();

host.Run();