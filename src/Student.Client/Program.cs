
using System.Net.Http.Json;

var apiBaseUrl = "http://localhost:5000";

using var httpClient = new HttpClient
{
    BaseAddress = new Uri(apiBaseUrl)
};

Console.WriteLine("=== COURSE REGISTRATION CLIENT ===");

try
{
    // 1. Xem danh sach hoc phan
    Console.WriteLine("\nDanh sach hoc phan:");

    var courses = await httpClient.GetFromJsonAsync<List<CourseDto>>(
        "/courses"
    );

    if (courses is not null)
    {
        foreach (var course in courses)
        {
            Console.WriteLine(
                $"{course.Id} - {course.Code} - {course.Name} " +
                $"({course.RegisteredCount}/{course.Capacity})"
            );
        }
    }

    // 2. Dang ky hoc phan
    Console.WriteLine("\nDang ky hoc phan:");

    var request = new CreateRegistrationRequest(1001, 1);

    var response = await httpClient.PostAsJsonAsync(
        "/registrations",
        request
    );

    Console.WriteLine(
        $"HTTP Status: {(int)response.StatusCode}"
    );

    var responseBody = await response.Content.ReadAsStringAsync();

    Console.WriteLine(responseBody);
}
catch (HttpRequestException ex)
{
    Console.WriteLine($"Loi ket noi API: {ex.Message}");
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
