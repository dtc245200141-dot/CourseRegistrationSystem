
using System.Net.Http.Json;

// Địa chỉ của Registration API
var apiBaseUrl = "http://localhost:5000";

// Tạo HttpClient
using var http = new HttpClient
{
    BaseAddress = new Uri(apiBaseUrl)
};

try
{
    // Gửi yêu cầu GET đến API
    var result = await http.GetFromJsonAsync<ApiResponse>("/");

    Console.WriteLine("=== COURSE REGISTRATION SYSTEM ===");
    Console.WriteLine($"Service: {result?.Service}");
    Console.WriteLine($"Status: {result?.Status}");
    Console.WriteLine($"Message: {result?.Message}");
}
catch (HttpRequestException ex)
{
    Console.WriteLine("Không thể kết nối đến Registration API.");
    Console.WriteLine(ex.Message);
}

record ApiResponse(
    string Service,
    string Status,
    string Message
);
