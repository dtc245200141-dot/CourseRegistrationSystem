
using Registration.Api.Models;

var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

// Dữ liệu học phần mẫu
var courses = new List<Course>
{
    new(1, "CNTT101", "Lap trinh C#", 2, 0),
    new(2, "CNTT102", "Co so du lieu", 3, 0),
    new(3, "CNTT103", "Phat trien ung dung phan tan", 1, 0)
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
            "Khong tim thay hoc phan"
        ));
    }

    return Results.Ok(course);
});

// 3. POST /registrations
// Đăng ký học phần
app.MapPost("/registrations", (CreateRegistrationRequest request) =>
{
    var course = courses.FirstOrDefault(
        c => c.Id == request.CourseId
    );

    if (course is null)
    {
        return Results.NotFound(new ApiError(
            "COURSE_NOT_FOUND",
            "Hoc phan khong ton tai"
        ));
    }

    if (request.StudentId <= 0)
    {
        return Results.BadRequest(new ApiError(
            "INVALID_STUDENT",
            "Ma sinh vien khong hop le"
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
            "Sinh vien da dang ky hoc phan nay"
        ));
    }

    if (course.RegisteredCount >= course.Capacity)
    {
        return Results.BadRequest(new ApiError(
            "COURSE_FULL",
            "Hoc phan da day"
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
app.MapDelete("/registrations/{id:int}", (int id) =>
{
    var registration = registrations.FirstOrDefault(
        r => r.Id == id && r.Status == "Registered"
    );

    if (registration is null)
    {
        return Results.NotFound(new ApiError(
            "REGISTRATION_NOT_FOUND",
            "Khong tim thay dang ky"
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

    return Results.Ok(new
    {
        message = "Huy dang ky thanh cong"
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

app.Run();
