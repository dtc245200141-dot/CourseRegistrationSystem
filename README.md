# Course Registration System

## 1. Giới thiệu

Hệ thống đăng ký học phần thời gian thực.

Dự án được xây dựng bằng C# và .NET 10, áp dụng các mô hình giao tiếp trong ứng dụng phân tán.

Hệ thống hướng đến việc hỗ trợ sinh viên xem danh sách học phần, đăng ký, hủy đăng ký và theo dõi số lượng chỗ còn lại.

## 2. Công nghệ

- C#
- .NET 10
- ASP.NET Core Minimal API
- HttpClient
- SignalR (dự kiến triển khai)
- gRPC (dự kiến triển khai)
- RabbitMQ (dự kiến triển khai)
- Docker (dự kiến triển khai)

## 3. Cấu trúc dự án

```text
CourseRegistrationSystem/
│
├── src/
│   ├── Registration.Api/
│   │   ├── Models/
│   │   │   ├── Course.cs
│   │   │   ├── Registration.cs
│   │   │   └── RegistrationDtos.cs
│   │   └── Program.cs
│   │
│   └── Student.Client/
│       └── Program.cs
│
├── docs/
│   └── architecture.md
│
├── CourseRegistrationSystem.slnx
├── README.md
└── .gitignore
```

## 4. Các chức năng đã xây dựng

### 4.1. RESTful API

| Phương thức | Endpoint                              | Chức năng                         |
| ----------- | ------------------------------------- | --------------------------------- |
| GET         | `/courses`                            | Lấy danh sách học phần            |
| GET         | `/courses/{id}`                       | Xem chi tiết học phần             |
| POST        | `/registrations`                      | Đăng ký học phần                  |
| DELETE      | `/registrations/{id}`                 | Hủy đăng ký học phần              |
| GET         | `/students/{studentId}/registrations` | Xem danh sách học phần đã đăng ký |

### 4.2. Quy tắc nghiệp vụ

- Kiểm tra học phần có tồn tại hay không.
- Kiểm tra mã sinh viên hợp lệ.
- Không cho phép sinh viên đăng ký trùng học phần.
- Từ chối đăng ký khi học phần đã đầy.
- Cập nhật số lượng sinh viên khi đăng ký thành công.
- Giảm số lượng sinh viên khi hủy đăng ký thành công.
- Trả về thông báo lỗi phù hợp khi yêu cầu không hợp lệ.

### 4.3. Giao tiếp Client - Server

- Student.Client sử dụng `HttpClient` để gửi HTTP Request.
- Registration.Api tiếp nhận và xử lý yêu cầu.
- Dữ liệu trao đổi được định dạng JSON.
- Client nhận HTTP Response và hiển thị kết quả.

## 5. Hướng dẫn chạy dự án

### 5.1. Yêu cầu môi trường

- .NET SDK 10
- Visual Studio Code hoặc IDE hỗ trợ C#

### 5.2. Chạy Registration.Api

```bash
dotnet run --project src/Registration.Api --urls http://localhost:5000
```

API chạy tại:

`http://localhost:5000`

### 5.3. Chạy Student.Client

Mở Terminal thứ hai và chạy:

```bash
dotnet run --project src/Student.Client
```

Lưu ý: Registration.Api phải đang chạy trước khi khởi động Student.Client.

## 6. Dữ liệu và lưu trữ

Hiện tại, dữ liệu học phần và đăng ký được lưu tạm thời trong bộ nhớ bằng `List<T>`.

Dữ liệu sẽ được khởi tạo lại khi Registration.Api khởi động lại.

## 7. Trạng thái thực hiện dự án

### Tuần 1: Khởi tạo dự án

- Tạo Solution CourseRegistrationSystem.
- Tạo Registration.Api.
- Tạo Student.Client.
- Xây dựng API kiểm tra trạng thái hoạt động.
- Thiết lập giao tiếp HTTP cơ bản giữa Client và API.
- Khởi tạo repository và đẩy mã nguồn lên GitHub.

### Tuần 2: Xây dựng RESTful API

- Xây dựng 5 REST API quản lý học phần và đăng ký.
- Sử dụng các phương thức HTTP GET, POST và DELETE.
- Xử lý các quy tắc nghiệp vụ đăng ký học phần.
- Sử dụng DTO để trao đổi dữ liệu JSON.
- Kết nối Student.Client với Registration.Api bằng HttpClient.
- Kiểm thử các trường hợp đăng ký thành công, đăng ký trùng, học phần đầy và hủy đăng ký.

### Tuần 3: Tích hợp SignalR để cập nhật thông tin thời gian thực

- Tích hợp SignalR vào Registration.Api để hỗ trợ giao tiếp thời gian thực giữa Server và Client.
- Xây dựng RegistrationHub để quản lý kết nối và theo dõi thông báo của sinh viên.
- Sử dụng Group để phân nhóm Client theo mã sinh viên.
- Tích hợp IHubContext để gửi thông báo từ REST API đến các Client đang theo dõi.
- Gửi thông báo thời gian thực khi sinh viên đăng ký hoặc hủy đăng ký học phần.
- Tích hợp Microsoft.AspNetCore.SignalR.Client vào Student.Client.
- Kết hợp RESTful API và SignalR: HttpClient xử lý yêu cầu dữ liệu, SignalR nhận thông báo từ Server.
- Xử lý tự động kết nối lại khi kết nối SignalR bị gián đoạn.
- Hiển thị thông báo kèm thời gian theo múi giờ Việt Nam (UTC+7).
- Kiểm thử chức năng thông báo trên nhiều Client, kiểm tra phân nhóm theo mã sinh viên và các sự kiện đăng ký, hủy đăng ký.

## 8. Kế hoạch phát triển tiếp theo

- Tuần 4: Thực hành GraphQL theo kế hoạch học tập.
- Tuần 5: Tích hợp gRPC giữa các service.
- Tuần 6: Tích hợp RabbitMQ.
- Tuần 7: Xây dựng cơ chế Pub/Sub, Notification Service và Audit Worker.
- Tuần 8: Đóng gói hệ thống bằng Docker và Docker Compose.
- Tuần 9: Tích hợp, kiểm thử và hoàn thiện báo cáo.

## 9. Repository

GitHub: https://github.com/dtc245200141-dot/CourseRegistrationSystem
