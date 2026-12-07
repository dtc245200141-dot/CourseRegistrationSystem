
namespace Registration.Api.Models;

// Dữ liệu gửi lên khi đăng ký học phần
public sealed record CreateRegistrationRequest(
    int StudentId,
    int CourseId
);

// Dữ liệu trả về khi đăng ký thành công
public sealed record RegistrationResponse(
    int Id,
    int StudentId,
    int CourseId,
    string Status
);

// Dữ liệu thông báo lỗi
public sealed record ApiError(
    string Code,
    string Message
);
