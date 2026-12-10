
using System.Net.Http.Json;
using Microsoft.AspNetCore.SignalR.Client;

var apiBaseUrl = args.Length > 0
    ? args[0].TrimEnd('/')
    : "http://localhost:5000";

var studentId = args.Length > 1 &&
                int.TryParse(args[1], out var parsedStudentId)
    ? parsedStudentId
    : 1001;

if (studentId <= 0)
{
    Console.WriteLine("Mã sinh viên không hợp lệ.");
    return;
}

using var httpClient = new HttpClient
{
    BaseAddress = new Uri(apiBaseUrl)
};

await using var connection = new HubConnectionBuilder()
    .WithUrl($"{apiBaseUrl}/hubs/registrations")
    .WithAutomaticReconnect()
    .Build();

// Nhan xac nhan dang ky theo doi
connection.On<string>("WatchStarted", message =>
{
    Console.WriteLine($"\n[SignalR] {message}");
});

// Nhan thong bao thay doi dang ky

connection.On<RegistrationNotification>(
    "RegistrationChanged",
    notification =>
    {
        // Cố định múi giờ Việt Nam UTC+7
        var vietnamTimeZone = TimeZoneInfo.FindSystemTimeZoneById(
            "Asia/Ho_Chi_Minh"
        );

        var vietnamTime = TimeZoneInfo.ConvertTime(
            notification.ChangedAt,
            vietnamTimeZone
        );

        Console.WriteLine();
        Console.WriteLine("========== THÔNG BÁO THỜI GIAN THỰC ==========");
        Console.WriteLine($"Sinh viên: {notification.StudentId}");
        Console.WriteLine($"Hành động: {notification.Action}");
        Console.WriteLine($"Học phần: {notification.CourseCode}");
        Console.WriteLine($"Tên học phần: {notification.CourseName}");
        Console.WriteLine($"Nội dung: {notification.Message}");
        Console.WriteLine(
            $"Thời gian: {vietnamTime:dd/MM/yyyy HH:mm:ss}"
        );
        Console.WriteLine("==============================================");
        Console.WriteLine();
        Console.Write("Chọn chức năng: ");
    }
);


// Theo doi trang thai ket noi
connection.Reconnecting += error =>
{
    Console.WriteLine(
        $"\n[SignalR] Mất kết nối. Đang thử kết nối lại: {error?.Message}"
    );
    return Task.CompletedTask;
};

connection.Reconnected += async connectionId =>
{
    Console.WriteLine(
        $"\n[SignalR] Đã kết nối lại: {connectionId}"
    );

    await connection.InvokeAsync("WatchStudent", studentId);
};

connection.Closed += error =>
{
    Console.WriteLine(
        $"\n[SignalR] Kết nối đã đóng: {error?.Message}"
    );
    return Task.CompletedTask;
};

try
{
    // Ket noi SignalR
    await connection.StartAsync();

    Console.WriteLine("Đã kết nối SignalR thành công.");

    // Dang ky theo doi sinh vien
    await connection.InvokeAsync("WatchStudent", studentId);

    Console.WriteLine($"Đang theo dõi sinh viên: {studentId}");

    Console.WriteLine("\n=== COURSE REGISTRATION CLIENT ===");

    bool running = true;

    while (running)
    {
        Console.WriteLine("\n---------- MENU ----------");
        Console.WriteLine("1. Xem danh sách học phần");
        Console.WriteLine("2. Dang ky hoc phan");
        Console.WriteLine("3. Huy dang ky");
        Console.WriteLine("4. Xem hoc phan da dang ky");
        Console.WriteLine("0. Thoat");
        Console.WriteLine("--------------------------");

        Console.Write("Chon chuc nang: ");
        var choice = Console.ReadLine();

        try
        {
            switch (choice)
            {
                case "1":
                    await GetCoursesAsync(httpClient);
                    break;

                case "2":
                    await RegisterCourseAsync(httpClient, studentId);
                    break;

                case "3":
                    await CancelRegistrationAsync(httpClient);
                    break;

                case "4":
                    await GetMyRegistrationsAsync(httpClient, studentId);
                    break;

                case "0":
                    running = false;
                    break;

                default:
                    Console.WriteLine("Lua chon khong hop le.");
                    break;
            }
        }
        catch (HttpRequestException ex)
        {
            Console.WriteLine($"Loi REST API: {ex.Message}");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Loi: {ex.Message}");
        }
    }
}
catch (Exception ex)
{
    Console.WriteLine($"Khong the ket noi SignalR: {ex.Message}");
}
finally
{
    if (connection.State != HubConnectionState.Disconnected)
    {
        await connection.StopAsync();
    }

    Console.WriteLine("\nDa dong Client.");
}

static async Task GetCoursesAsync(HttpClient http)
{
    Console.WriteLine("\nDanh sach hoc phan:");

    var courses = await http.GetFromJsonAsync<List<CourseDto>>("/courses");

    if (courses is null || courses.Count == 0)
    {
        Console.WriteLine("Khong co hoc phan.");
        return;
    }

    foreach (var course in courses)
    {
        Console.WriteLine(
            $"{course.Id} - {course.Code} - {course.Name} " +
            $"({course.RegisteredCount}/{course.Capacity})"
        );
    }
}

static async Task RegisterCourseAsync(HttpClient http, int studentId)
{
    Console.Write("Nhap ma hoc phan can dang ky: ");

    if (!int.TryParse(Console.ReadLine(), out var courseId))
    {
        Console.WriteLine("Ma hoc phan khong hop le.");
        return;
    }

    var request = new CreateRegistrationRequest(
        studentId,
        courseId
    );

    var response = await http.PostAsJsonAsync(
        "/registrations",
        request
    );

    Console.WriteLine($"HTTP Status: {(int)response.StatusCode}");

    var body = await response.Content.ReadAsStringAsync();

    Console.WriteLine(body);
}

static async Task CancelRegistrationAsync(HttpClient http)
{
    Console.Write("Nhap ma dang ky can huy: ");

    if (!int.TryParse(Console.ReadLine(), out var registrationId))
    {
        Console.WriteLine("Ma dang ky khong hop le.");
        return;
    }

    var response = await http.DeleteAsync(
        $"/registrations/{registrationId}"
    );

    Console.WriteLine($"HTTP Status: {(int)response.StatusCode}");

    var body = await response.Content.ReadAsStringAsync();

    Console.WriteLine(body);
}

static async Task GetMyRegistrationsAsync(HttpClient http, int studentId)
{
    var registrations =
        await http.GetFromJsonAsync<List<RegistrationDto>>(
            $"/students/{studentId}/registrations"
        );

    Console.WriteLine("\nHoc phan da dang ky:");

    if (registrations is null || registrations.Count == 0)
    {
        Console.WriteLine("Chua co hoc phan nao.");
        return;
    }

    foreach (var registration in registrations)
    {
        Console.WriteLine(
            $"Ma DK: {registration.RegistrationId} | " +
            $"{registration.Code} - {registration.Name} | " +
            $"{registration.Status}"
        );
    }
}

public sealed record CourseDto(
    int Id,
    string Code,
    string Name,
    int Capacity,
    int RegisteredCount
);

public sealed record CreateRegistrationRequest(
    int StudentId,
    int CourseId
);

public sealed record RegistrationDto(
    int RegistrationId,
    int StudentId,
    int CourseId,
    string Code,
    string Name,
    string Status
);

public sealed record RegistrationNotification(
    string Action,
    int RegistrationId,
    int StudentId,
    int CourseId,
    string CourseCode,
    string CourseName,
    string Message,
    DateTimeOffset ChangedAt
);
