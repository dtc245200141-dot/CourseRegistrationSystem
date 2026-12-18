# Hệ thống đăng ký học phần thời gian thực

**Real-time Course Registration System**

## 1. Giới thiệu

Hệ thống đăng ký học phần thời gian thực là dự án môn học **Phát triển ứng dụng phân tán**, được xây dựng bằng C# và .NET 10.

Hệ thống hỗ trợ sinh viên xem danh sách học phần, đăng ký, hủy đăng ký và theo dõi tình trạng sức chứa học phần. Các thành phần trong hệ thống giao tiếp với nhau thông qua nhiều mô hình trao đổi thông điệp nhằm mô phỏng kiến trúc của một ứng dụng phân tán.

### Mục tiêu

- Xây dựng hệ thống đăng ký học phần theo mô hình Client - Server.
- Áp dụng REST API cho giao tiếp giữa Client và Server.
- Sử dụng SignalR để cập nhật thông tin thời gian thực.
- Sử dụng gRPC cho giao tiếp giữa các dịch vụ.
- Tích hợp RabbitMQ để hỗ trợ xử lý thông điệp bất đồng bộ và Pub/Sub.
- Tổ chức các dịch vụ độc lập, hướng đến khả năng mở rộng và triển khai bằng Docker.

## 2. Công nghệ sử dụng

### Đã triển khai

- **C# / .NET 10:** Ngôn ngữ và nền tảng phát triển.
- **ASP.NET Core Minimal API:** Xây dựng REST API.
- **HttpClient:** Giao tiếp HTTP giữa Student.Client và Registration.Api.
- **SignalR:** Gửi thông báo thời gian thực từ Server đến Client.
- **gRPC:** Giao tiếp giữa Registration.Api và CourseCapacity.GrpcService.
- **Protocol Buffers:** Định nghĩa hợp đồng giao tiếp gRPC.

### Dự kiến triển khai

- **RabbitMQ:** Hệ thống môi giới thông điệp.
- **Pub/Sub:** Phát hành và đăng ký nhận sự kiện.
- **Database:** Lưu trữ dữ liệu lâu dài.
- **Docker / Docker Compose:** Đóng gói và triển khai các dịch vụ.

## 3. Kiến trúc hệ thống

Hệ thống hiện tại gồm ba thành phần chính:

| Thành phần                 | Vai trò                                                                                            |
| -------------------------- | -------------------------------------------------------------------------------------------------- |
| Student.Client             | Ứng dụng phía sinh viên, gửi yêu cầu REST và nhận thông báo SignalR.                               |
| Registration.Api           | Tiếp nhận yêu cầu đăng ký, kiểm tra nghiệp vụ, quản lý thông tin đăng ký và gửi thông báo SignalR. |
| CourseCapacity.GrpcService | Quản lý sức chứa học phần, kiểm tra chỗ trống, giữ chỗ và giải phóng chỗ thông qua gRPC.           |

### Mô hình giao tiếp

1. Student.Client gửi yêu cầu HTTP đến Registration.Api.
2. Registration.Api kiểm tra thông tin sinh viên, học phần và đăng ký trùng.
3. Registration.Api gọi CourseCapacity.GrpcService bằng gRPC để kiểm tra và giữ chỗ.
4. Khi đăng ký thành công, Registration.Api lưu thông tin đăng ký và gửi thông báo qua SignalR.
5. Khi sinh viên hủy đăng ký, Registration.Api gọi gRPC để giải phóng chỗ và gửi thông báo cập nhật.

### Các công nghệ giao tiếp

- **REST:** Giao tiếp yêu cầu - phản hồi giữa Student.Client và Registration.Api.
- **SignalR:** Gửi thông báo thay đổi trạng thái đăng ký theo thời gian thực.
- **gRPC:** Giao tiếp dịch vụ - dịch vụ để quản lý sức chứa học phần.

## 4. Cấu trúc dự án

```text
CourseRegistrationSystem/
│
├── src/
│   ├── Registration.Api/
│   │   ├── Hubs/
│   │   │   └── RegistrationHub.cs
│   │   ├── Models/
│   │   │   ├── Course.cs
│   │   │   ├── Registration.cs
│   │   │   └── RegistrationDtos.cs
│   │   ├── Program.cs
│   │   ├── Registration.Api.csproj
│   │   └── appsettings.json
│   │
│   ├── Student.Client/
│   │   ├── Program.cs
│   │   └── Student.Client.csproj
│   │
│   └── CourseCapacity.GrpcService/
│       ├── Protos/
│       │   └── course_capacity.proto
│       ├── Services/
│       │   └── CourseCapacityService.cs
│       ├── Program.cs
│       └── CourseCapacity.GrpcService.csproj
│
├── docs/
│   └── architecture.md
│
├── CourseRegistrationSystem.slnx
├── README.md
└── .gitignore
```

## 5. Các chức năng đã xây dựng

### 5.1. RESTful API

| Phương thức | Endpoint                              | Chức năng                                        |
| ----------- | ------------------------------------- | ------------------------------------------------ |
| GET         | `/courses`                            | Lấy danh sách học phần và tình trạng sức chứa.   |
| GET         | `/courses/{id}`                       | Xem chi tiết học phần.                           |
| POST        | `/registrations`                      | Đăng ký học phần.                                |
| DELETE      | `/registrations/{id}`                 | Hủy đăng ký học phần.                            |
| GET         | `/students/{studentId}/registrations` | Xem danh sách học phần đã đăng ký của sinh viên. |

### 5.2. Quy tắc nghiệp vụ

- Kiểm tra học phần có tồn tại hay không.
- Kiểm tra mã sinh viên hợp lệ.
- Không cho phép sinh viên đăng ký trùng học phần.
- Từ chối đăng ký khi học phần đã đầy.
- Giữ chỗ khi đăng ký thành công.
- Giải phóng chỗ khi hủy đăng ký thành công.
- Đồng bộ số lượng chỗ còn lại thông qua CourseCapacity.GrpcService.
- Trả về mã HTTP và thông báo lỗi phù hợp khi yêu cầu không hợp lệ.

### 5.3. SignalR – Thông báo thời gian thực

- Tích hợp SignalR vào Registration.Api.
- Xây dựng RegistrationHub để quản lý kết nối.
- Sử dụng Group để phân nhóm Client theo mã sinh viên.
- Sử dụng IHubContext để gửi thông báo từ API.
- Gửi sự kiện khi sinh viên đăng ký hoặc hủy đăng ký học phần.
- Student.Client kết hợp HttpClient và SignalR Client.
- Hỗ trợ kết nối lại và tham gia lại Group khi kết nối được khôi phục.
- Hiển thị thời gian thông báo theo múi giờ Việt Nam (UTC+7).

### 5.4. gRPC – Quản lý sức chứa học phần

Xây dựng dịch vụ CourseCapacity.GrpcService riêng biệt để quản lý số lượng chỗ của từng học phần.

Các RPC được triển khai:

| RPC               | Chức năng                                 |
| ----------------- | ----------------------------------------- |
| `GetAvailability` | Kiểm tra sức chứa và số chỗ còn lại.      |
| `ReserveSeat`     | Giữ chỗ cho sinh viên đăng ký học phần.   |
| `ReleaseSeat`     | Giải phóng chỗ khi sinh viên hủy đăng ký. |

Các kết quả nghiệp vụ được định nghĩa trong file `course_capacity.proto`, bao gồm đăng ký thành công, học phần không tồn tại, học phần đã đầy, đăng ký trùng và không tìm thấy lượt giữ chỗ.

Registration.Api sử dụng gRPC Client để giao tiếp với dịch vụ quản lý sức chứa.

## 6. Hướng dẫn cài đặt và chạy dự án

### 6.1. Yêu cầu môi trường

- .NET SDK 10.
- Visual Studio Code hoặc IDE hỗ trợ C#.
- Terminal.
- Git.

Kiểm tra phiên bản .NET:

```bash
dotnet --version
```

### 6.2. Tải mã nguồn và build

```bash
git clone https://github.com/dtc245200141-dot/CourseRegistrationSystem.git
cd CourseRegistrationSystem
dotnet restore
dotnet build
```

### 6.3. Khởi động CourseCapacity.GrpcService

Mở Terminal thứ nhất:

```bash
dotnet run --project src/CourseCapacity.GrpcService
```

Dịch vụ gRPC sử dụng địa chỉ:

`http://localhost:5201`

### 6.4. Khởi động Registration.Api

Mở Terminal thứ hai:

```bash
dotnet run --project src/Registration.Api --urls http://localhost:5000
```

Registration.Api chạy tại:

`http://localhost:5000`

API sử dụng địa chỉ gRPC `http://localhost:5201` được cấu hình trong `appsettings.json`.

### 6.5. Khởi động Student.Client

Mở Terminal thứ ba:

```bash
dotnet run --project src/Student.Client
```

Lưu ý:

- Cần khởi động CourseCapacity.GrpcService và Registration.Api trước Student.Client.
- Giữ các Terminal của hai dịch vụ đang chạy trong quá trình kiểm thử.
- Nếu khởi động lại một dịch vụ đang sử dụng dữ liệu In-memory, cần lưu ý trạng thái giữa các dịch vụ có thể không còn đồng bộ.

## 7. Kiểm thử REST API

Có thể sử dụng Terminal và lệnh curl để kiểm thử.

### Lấy danh sách học phần

```bash
curl http://localhost:5000/courses
```

### Xem chi tiết học phần

```bash
curl http://localhost:5000/courses/1
```

### Đăng ký học phần

```bash
curl -i -X POST http://localhost:5000/registrations \
-H "Content-Type: application/json" \
-d '{"studentId":1001,"courseId":1}'
```

### Hủy đăng ký

```bash
curl -i -X DELETE http://localhost:5000/registrations/1
```

### Xem danh sách học phần đã đăng ký

```bash
curl http://localhost:5000/students/1001/registrations
```

## 8. Dữ liệu và lưu trữ

Ở giai đoạn hiện tại, hệ thống sử dụng dữ liệu In-memory.

- Registration.Api lưu thông tin học phần và đăng ký trong bộ nhớ.
- CourseCapacity.GrpcService lưu thông tin sức chứa và danh sách sinh viên giữ chỗ trong bộ nhớ.
- Dữ liệu được khởi tạo lại khi tiến trình tương ứng khởi động lại.
- Hai dịch vụ chạy độc lập nên trạng thái In-memory không được chia sẻ trực tiếp.

**Hạn chế hiện tại:** Dữ liệu chưa được lưu trữ bền vững bằng Database. Việc khởi động lại riêng lẻ một dịch vụ có thể gây mất đồng bộ trạng thái giữa các dịch vụ. Đây là nội dung cần cải thiện trong giai đoạn tiếp theo.

## 9. Tiến độ thực hiện dự án

### Tuần 1: Khởi tạo dự án

- Tạo Solution CourseRegistrationSystem.
- Tạo Registration.Api.
- Tạo Student.Client.
- Xây dựng API kiểm tra trạng thái hoạt động.
- Thiết lập giao tiếp HTTP cơ bản giữa Client và API.
- Khởi tạo repository và đẩy mã nguồn lên GitHub.

**Trạng thái:** Hoàn thành.

### Tuần 2: Xây dựng RESTful API

- Xây dựng 5 REST API quản lý học phần và đăng ký.
- Sử dụng các phương thức HTTP GET, POST và DELETE.
- Xử lý các quy tắc nghiệp vụ đăng ký học phần.
- Sử dụng DTO để trao đổi dữ liệu JSON.
- Kết nối Student.Client với Registration.Api bằng HttpClient.
- Kiểm thử các trường hợp đăng ký thành công, đăng ký trùng, học phần đầy và hủy đăng ký.

**Trạng thái:** Hoàn thành.

### Tuần 3: Tích hợp SignalR

- Tích hợp SignalR vào Registration.Api.
- Xây dựng RegistrationHub.
- Sử dụng Group để phân nhóm Client theo mã sinh viên.
- Sử dụng IHubContext để gửi thông báo từ REST API.
- Gửi thông báo khi sinh viên đăng ký hoặc hủy đăng ký học phần.
- Tích hợp SignalR Client vào Student.Client.
- Kết hợp REST API và SignalR.
- Xử lý kết nối lại và tham gia lại Group.
- Hiển thị thời gian theo múi giờ Việt Nam (UTC+7).
- Kiểm thử thông báo thời gian thực.

**Trạng thái:** Hoàn thành.

### Tuần 4: Tích hợp gRPC quản lý sức chứa

- Tạo project CourseCapacity.GrpcService.
- Định nghĩa hợp đồng giao tiếp bằng Protocol Buffers.
- Xây dựng các RPC GetAvailability, ReserveSeat và ReleaseSeat.
- Tích hợp gRPC Client vào Registration.Api.
- Chuyển việc kiểm tra, giữ chỗ và giải phóng chỗ sang dịch vụ gRPC.
- Kiểm tra trường hợp học phần đầy và đăng ký trùng.
- Kiểm thử đăng ký, hủy đăng ký và khả năng giải phóng chỗ.
- Build và tích hợp các project trong Solution.

**Trạng thái:** Hoàn thành.

### Các giai đoạn tiếp theo

- **Tuần 5:** Định hướng tích hợp RabbitMQ để hỗ trợ xử lý thông điệp bất đồng bộ và Pub/Sub.
- **Tuần 6:** Xây dựng cơ chế Pub/Sub và xử lý sự kiện.
- **Tuần 7:** Phát triển Notification Service và Audit Worker.
- **Tuần 8:** Tích hợp Database và hoàn thiện cơ chế lưu trữ dữ liệu.
- **Tuần 9:** Đóng gói hệ thống bằng Docker, Docker Compose, kiểm thử tích hợp và hoàn thiện báo cáo.

_Lưu ý: Kế hoạch các tuần tiếp theo có thể được điều chỉnh theo yêu cầu thực tế của đề tài và hướng dẫn của giảng viên._

## 10. Repository

GitHub: https://github.com/dtc245200141-dot/CourseRegistrationSystem
