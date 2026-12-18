
using Microsoft.AspNetCore.Server.Kestrel.Core;
using CourseCapacity.GrpcService.Services;

var builder = WebApplication.CreateBuilder(args);

// Cau hinh gRPC Server su dung HTTP/2
builder.WebHost.ConfigureKestrel(options =>
{
    options.ListenLocalhost(5201, listenOptions =>
    {
        listenOptions.Protocols = HttpProtocols.Http2;
    });
});

// Dang ky gRPC
builder.Services.AddGrpc();

// Dung chung mot CourseCapacityService cho tat ca cac yeu cau
builder.Services.AddSingleton<CourseCapacityService>();

var app = builder.Build();

// Anh xa gRPC Service
app.MapGrpcService<CourseCapacityService>();

app.MapGet("/", () =>
    "Course Capacity gRPC Service is running.");

app.Run();
