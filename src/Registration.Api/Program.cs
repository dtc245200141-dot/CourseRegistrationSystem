
using Registration.Api.Models;
using Microsoft.AspNetCore.SignalR;
using Registration.Api.Hubs;

var builder = WebApplication.CreateBuilder(args);

// Đăng ký dịch vụ SignalR
builder.Services.AddSignalR();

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
// Xem danh sách học phần
app.MapGet("/courses", () =>
{
    return Results.Ok(courses);
});

// 2. GET /courses/{id}
// Xem chi tiết học phần
app.MapGet("/courses/{id:int}", (int id) =>
{
    var course = courses.FirstOrDefault(c => c.Id == id);

    if (course is null)
    {
        return Results.NotFound(new ApiError(
            "COURSE_NOT_FOUND",
            "Không tìm thấy học phần"
        ));
    }

    return Results.Ok(course);
});

// 3. POST /registrations
// Đăng ký học phần

// 3. POST /registrations
// Đăng ký học phần
app.MapPost("/registrations", async (
    CreateRegistrationRequest request,
    IHubContext<RegistrationHub> hubContext) =>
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
            "Sinh viên đã đăng kí học phần này"
        ));
    }

    if (course.RegisteredCount >= course.Capacity)
    {
        return Results.BadRequest(new ApiError(
            "COURSE_FULL",
            "Học phần đã đầy"
        ));
    }

    var registration = new CourseRegistration(
        nextRegistrationId++,
        request.StudentId,
        request.CourseId,
        "Registered"
    );

    registrations.Add(registration);

    var index = courses.FindIndex(c => c.Id == course.Id);

    courses[index] = course with
    {
        RegisteredCount = course.RegisteredCount + 1
    };

    // Gửi thông báo SignalR đến các Client theo dõi sinh viên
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

    // Trả về kết quả REST API như Tuần 2
    return Results.Created(
        $"/registrations/{registration.Id}",
        new RegistrationResponse(
            registration.Id,
            registration.StudentId,
            registration.CourseId,
            registration.Status
        )
    );
});

// 4. DELETE /registrations/{id}
// Hủy đăng ký học phần
app.MapDelete("/registrations/{id:int}", async (
    int id,
    IHubContext<RegistrationHub> hubContext) =>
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

    registrations.Remove(registration);

    var course = courses.FirstOrDefault(
        c => c.Id == registration.CourseId
    );

    if (course is not null)
    {
        var index = courses.FindIndex(c => c.Id == course.Id);

        courses[index] = course with
        {
            RegisteredCount = Math.Max(
                0,
                course.RegisteredCount - 1
            )
        };
    }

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
            Message = $"Sinh vien {registration.StudentId} đã hủy đăng ký học phần.",
            ChangedAt = DateTimeOffset.UtcNow
        }
    );

return Results.Ok(new
{
    message = "Hủy đăng ký thành công"
});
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
