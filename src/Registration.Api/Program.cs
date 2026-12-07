
var builder = WebApplication.CreateBuilder(args);

var app = builder.Build();

// API kiểm tra trạng thái hoạt động
app.MapGet("/", () =>
{
    return Results.Ok(new
    {
        service = "Registration.Api",
        status = "running",
        message = "Course Registration System is working"
    });
});

app.Run();
