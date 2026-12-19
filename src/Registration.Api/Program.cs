
using Registration.Api.Models;
using Microsoft.AspNetCore.SignalR;
using Registration.Api.Hubs;
using CourseCapacity.GrpcService;
using Grpc.Core;
using Registration.Api.Messaging;
using Messaging.Contracts;
using CapacityGrpc =
    CourseCapacity.GrpcService.CourseCapacity;
var builder = WebApplication.CreateBuilder(args);

// Đăng ký dịch vụ SignalR
builder.Services.AddSignalR();

// Đăng ký RabbitMQ Publisher
builder.Services.AddSingleton<RabbitMqPublisher>();

builder.Services.AddGrpcClient<CapacityGrpc.CourseCapacityClient>(
    options =>
    {
        options.Address = new Uri(
            builder.Configuration["Grpc:CourseCapacityUrl"]!
        );
    });
var app = builder.Build();

// Dữ liệu học phần mẫu
var courses = new List<Course>
{
    new(1, "CNTT101", "Lập trinh C#", 2, 0),
    new(2, "CNTT102", "Cơ sở dữ liệu", 3, 0),
    new(3, "CNTT103", "Phát triển ứng dụng phân tán", 1, 0)
};

// Danh sách đăng ký
var registrations = new List<CourseRegistration>();

int nextRegistrationId = 1;

// API gốc
app.MapGet("/", () =>
{
    return Results.Ok(new
    {
        service = "Registration.Api",
        status = "running"
    });
});


// 1. GET /courses
// Xem danh sách học phần và số chỗ từ gRPC
app.MapGet("/courses", async (
    CapacityGrpc.CourseCapacityClient grpcClient) =>
{
    try
    {
        var result = new List<object>();

        foreach (var course in courses)
        {
            var availability = await grpcClient.GetAvailabilityAsync(
                new GetAvailabilityRequest
                {
                    CourseId = course.Id
                }
            );

            if (!availability.Found)
            {
                return Results.Problem(
                    title: "COURSE_CAPACITY_NOT_FOUND",
                    detail: $"Không tìm thấy dữ liệu sức chứa của học phần {course.Id}.",
                    statusCode: 503
                );
            }

            result.Add(new
            {
                course.Id,
                course.Code,
                course.Name,
                Capacity = availability.Capacity,
                RegisteredCount = availability.ReservedCount,
                AvailableSeats = availability.AvailableSeats
            });
        }

        return Results.Ok(result);
    }
    catch (RpcException)
    {
        return Results.Problem(
            title: "GRPC_UNAVAILABLE",
            detail: "Không thể kết nối CourseCapacity gRPC Service.",
            statusCode: 503
        );
    }
});



// 2. GET /courses/{id}
// Xem chi tiết học phần và số chỗ từ gRPC
app.MapGet("/courses/{id:int}", async (
    int id,
    CapacityGrpc.CourseCapacityClient grpcClient) =>
{
    var course = courses.FirstOrDefault(c => c.Id == id);

    if (course is null)
    {
        return Results.NotFound(new ApiError(
            "COURSE_NOT_FOUND",
            "Không tìm thấy học phần"
        ));
    }

    try
    {
        var availability = await grpcClient.GetAvailabilityAsync(
            new GetAvailabilityRequest
            {
                CourseId = course.Id
            }
        );

        if (!availability.Found)
        {
            return Results.Problem(
                title: "COURSE_CAPACITY_NOT_FOUND",
                detail: "Không tìm thấy dữ liệu sức chứa của học phần.",
                statusCode: 503
            );
        }

        return Results.Ok(new
        {
            course.Id,
            course.Code,
            course.Name,
            Capacity = availability.Capacity,
            RegisteredCount = availability.ReservedCount,
            AvailableSeats = availability.AvailableSeats
        });
    }
    catch (RpcException)
    {
        return Results.Problem(
            title: "GRPC_UNAVAILABLE",
            detail: "Không thể kết nối CourseCapacity gRPC Service.",
            statusCode: 503
        );
    }
});



// 3. POST /registrations
// Đăng ký học phần thông qua gRPC
app.MapPost("/registrations", async (
    CreateRegistrationRequest request,
    IHubContext<RegistrationHub> hubContext,
    CapacityGrpc.CourseCapacityClient grpcClient,
    RabbitMqPublisher publisher) =>
{
    var course = courses.FirstOrDefault(
        c => c.Id == request.CourseId
    );

    if (course is null)
    {
        return Results.NotFound(new ApiError(
            "COURSE_NOT_FOUND",
            "Học phần không tồn tại"
        ));
    }

    if (request.StudentId <= 0)
    {
        return Results.BadRequest(new ApiError(
            "INVALID_STUDENT",
            "Mã sinh viên không hợp lệ"
        ));
    }

    var duplicate = registrations.Any(r =>
        r.StudentId == request.StudentId &&
        r.CourseId == request.CourseId &&
        r.Status == "Registered"
    );

    if (duplicate)
    {
        return Results.BadRequest(new ApiError(
            "DUPLICATE_REGISTRATION",
            "Sinh viên đã đăng ký học phần này"
        ));
    }

    try
    {
        // Gọi gRPC để giữ chỗ
        var reserveResult = await grpcClient.ReserveSeatAsync(
            new ReserveSeatRequest
            {
                StudentId = request.StudentId,
                CourseId = request.CourseId
            }
        );

        if (reserveResult.Result == CapacityResult.CourseFull)
        {
            return Results.BadRequest(new ApiError(
                "COURSE_FULL",
                "Học phần đã đầy"
            ));
        }

        if (reserveResult.Result == CapacityResult.AlreadyReserved)
        {
            return Results.BadRequest(new ApiError(
                "DUPLICATE_REGISTRATION",
                "Sinh viên đã giữ chỗ học phần này"
            ));
        }

        if (reserveResult.Result != CapacityResult.Success)
        {
            return Results.BadRequest(new ApiError(
                "RESERVATION_FAILED",
                "Không thể giữ chỗ học phần"
            ));
        }

        var registration = new CourseRegistration(
            nextRegistrationId,
            request.StudentId,
            request.CourseId,
            "Registered"
        );

        try
        {
            registrations.Add(registration);
            nextRegistrationId++;
        }
        catch
        {
            // Nếu tạo bản ghi thất bại, trả lại chỗ cho gRPC
            await grpcClient.ReleaseSeatAsync(
                new ReleaseSeatRequest
                {
                    StudentId = request.StudentId,
                    CourseId = request.CourseId
                }
            );

            throw;
        }

        // Gửi thông báo SignalR sau khi đăng ký thành công
        await hubContext.Clients
            .Group($"student:{registration.StudentId}")
            .SendAsync(
                "RegistrationChanged",
                new
                {
                    Action = "Registered",
                    RegistrationId = registration.Id,
                    StudentId = registration.StudentId,
                    CourseId = course.Id,
                    CourseCode = course.Code,
                    CourseName = course.Name,
                    Message = $"Sinh vien {registration.StudentId} da dang ky hoc phan {course.Code}.",
                    ChangedAt = DateTimeOffset.UtcNow
                }
            );
        // Gửi sự kiện đăng ký vào RabbitMQ
        await publisher.PublishAsync(new RegistrationEvent
                {
                    RegistrationId = registration.Id,
                    StudentId = registration.StudentId,
                    CourseId = registration.CourseId,
                    EventType = "Registered",
                    OccurredAtUtc = DateTime.UtcNow
                }
            );
        return Results.Created(
            $"/registrations/{registration.Id}",
            new RegistrationResponse(
                registration.Id,
                registration.StudentId,
                registration.CourseId,
                registration.Status
            )
        );
    }
    catch (RpcException)
    {
        return Results.Problem(
            title: "GRPC_UNAVAILABLE",
            detail: "Không thể kết nối CourseCapacity gRPC Service.",
            statusCode: 503
        );
    }
});


 // 4. DELETE /registrations/{id}
 // Hủy đăng ký học phần thông qua gRPC
app.MapDelete("/registrations/{id:int}", async (
    int id,
    IHubContext<RegistrationHub> hubContext,
    CapacityGrpc.CourseCapacityClient grpcClient,
    RabbitMqPublisher publisher) =>
{
    var registration = registrations.FirstOrDefault(
        r => r.Id == id && r.Status == "Registered"
    );

    if (registration is null)
    {
        return Results.NotFound(new ApiError(
            "REGISTRATION_NOT_FOUND",
            "Không tìm thấy đăng ký"
        ));
    }

    var course = courses.FirstOrDefault(
        c => c.Id == registration.CourseId
    );

    try
    {
        // Gọi gRPC để trả lại chỗ
        var releaseResult = await grpcClient.ReleaseSeatAsync(
            new ReleaseSeatRequest
            {
                StudentId = registration.StudentId,
                CourseId = registration.CourseId
            }
        );

        if (releaseResult.Result != CapacityResult.Success)
        {
            return Results.BadRequest(new ApiError(
                "RELEASE_FAILED",
                "Không thể trả lại chỗ học phần"
            ));
        }

       // Chỉ xóa bản ghi sau khi gRPC trả chỗ thành công
if (!registrations.Remove(registration))
{
    // Hoàn tác việc trả chỗ nếu không xóa được bản ghi
    await grpcClient.ReserveSeatAsync(
        new ReserveSeatRequest
        {
            StudentId = registration.StudentId,
            CourseId = registration.CourseId
        }
    );

    return Results.Problem(
        title: "REGISTRATION_DELETE_FAILED",
        detail: "Không thể xóa bản ghi đăng ký.",
        statusCode: 500
    );
}

        // Gửi thông báo SignalR
        await hubContext.Clients
            .Group($"student:{registration.StudentId}")
            .SendAsync(
                "RegistrationChanged",
                new
                {
                    Action = "Cancelled",
                    RegistrationId = registration.Id,
                    StudentId = registration.StudentId,
                    CourseId = registration.CourseId,
                    CourseCode = course?.Code ?? "",
                    CourseName = course?.Name ?? "",
                    Message = $"Sinh vien {registration.StudentId} da huy dang ky hoc phan.",
                    ChangedAt = DateTimeOffset.UtcNow
                }
            );
        // Gửi sự kiện hủy đăng ký vào RabbitMQ
        await publisher.PublishAsync(new RegistrationEvent
                {
                    RegistrationId = registration.Id,
                    StudentId = registration.StudentId,
                    CourseId = registration.CourseId,
                    EventType = "Cancelled",
                    OccurredAtUtc = DateTime.UtcNow
                }
            );
        return Results.Ok(new
        {
            message = "Hủy đăng ký thành công",
            availableSeats = releaseResult.AvailableSeats
        });
    }
    catch (RpcException)
    {
        return Results.Problem(
            title: "GRPC_UNAVAILABLE",
            detail: "Không thể kết nối CourseCapacity gRPC Service.",
            statusCode: 503
        );
    }
});


// 5. GET /students/{studentId}/registrations
// Xem danh sách học phần sinh viên đã đăng ký
app.MapGet(
    "/students/{studentId:int}/registrations",
    (int studentId) =>
{
    var result = registrations
        .Where(r =>
            r.StudentId == studentId &&
            r.Status == "Registered"
        )
        .Select(r =>
        {
            var course = courses.First(c => c.Id == r.CourseId);

            return new
            {
                RegistrationId = r.Id,
                r.StudentId,
                CourseId = course.Id,
                course.Code,
                course.Name,
                r.Status
            };
        })
        .ToList();

    return Results.Ok(result);
});
// Ánh xạ Hub
app.MapHub<RegistrationHub>("/hubs/registrations");

app.Run();
