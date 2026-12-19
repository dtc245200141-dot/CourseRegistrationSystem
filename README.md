# Hệ thống đăng ký học phần thời gian thực

**Real-time Course Registration System**

## 1. Giới thiệu

Hệ thống đăng ký học phần thời gian thực là dự án môn học **Phát triển ứng dụng phân tán**, được xây dựng bằng C# và .NET 10.

Hệ thống hỗ trợ sinh viên xem danh sách học phần, đăng ký, hủy đăng ký và theo dõi tình trạng sức chứa học phần. Các thành phần trong hệ thống giao tiếp với nhau thông qua nhiều mô hình trao đổi thông điệp, nhằm mô phỏng kiến trúc của một ứng dụng phân tán.

### Mục tiêu

- Xây dựng hệ thống đăng ký học phần theo mô hình Client - Server.
- Áp dụng REST API cho giao tiếp giữa Client và Server.
- Sử dụng SignalR để cập nhật thông tin theo thời gian thực.
- Sử dụng gRPC cho giao tiếp giữa các dịch vụ.
- Tích hợp RabbitMQ để gửi và xử lý thông điệp bất đồng bộ.
- Tổ chức các dịch vụ độc lập, hướng đến khả năng mở rộng và triển khai bằng Docker.

## 2. Công nghệ sử dụng

### Đã triển khai

- **C# / .NET 10:** Ngôn ngữ và nền tảng phát triển.
- **ASP.NET Core Minimal API:** Xây dựng REST API.
- **HttpClient:** Giao tiếp HTTP giữa Student.Client và Registration.Api.
- **SignalR:** Gửi thông báo thay đổi trạng thái đăng ký theo thời gian thực.
- **gRPC:** Giao tiếp giữa Registration.Api và CourseCapacity.GrpcService.
- **Protocol Buffers:** Định nghĩa hợp đồng giao tiếp gRPC.
- **RabbitMQ:** Message Broker tiếp nhận và phân phối thông điệp.
- **RabbitMQ.Client:** Thư viện kết nối RabbitMQ từ Registration.Api và Registration.Worker.
- **BackgroundService:** Xây dựng Worker chạy nền để nhận và xử lý thông điệp.
- **System.Text.Json:** Tuần tự hóa và giải tuần tự hóa thông điệp JSON.
- **Docker:** Chạy RabbitMQ bằng Docker Container.
- **Git / GitHub:** Quản lý mã nguồn và lịch sử phát triển dự án.

### Dự kiến triển khai

- **Database:** Lưu trữ dữ liệu lâu dài.
- **Docker Compose:** Quản lý và triển khai nhiều dịch vụ cùng lúc.
- **Notification Service:** Tách riêng dịch vụ gửi thông báo.
- **Audit Worker:** Lưu lịch sử các sự kiện đăng ký và hủy đăng ký.

## 3. Kiến trúc hệ thống

### 3.1. Các thành phần

| Thành phần                 | Vai trò                                                                                                          |
| -------------------------- | ---------------------------------------------------------------------------------------------------------------- |
| Student.Client             | Ứng dụng phía sinh viên, gửi yêu cầu REST và nhận thông báo SignalR.                                             |
| Registration.Api           | Tiếp nhận yêu cầu đăng ký, xử lý nghiệp vụ, giao tiếp gRPC, gửi thông báo SignalR và phát hành sự kiện RabbitMQ. |
| CourseCapacity.GrpcService | Quản lý sức chứa học phần, kiểm tra chỗ trống, giữ chỗ và giải phóng chỗ thông qua gRPC.                         |
| Messaging.Contracts        | Chứa cấu trúc thông điệp RegistrationEvent dùng chung giữa API và Worker.                                        |
| Registration.Worker        | Chạy nền, nhận thông điệp từ RabbitMQ và xử lý sự kiện đăng ký/hủy đăng ký.                                      |
| RabbitMQ                   | Message Broker trung gian tiếp nhận và phân phối thông điệp đến Consumer.                                        |

### 3.2. Mô hình giao tiếp

**Luồng giao tiếp đồng bộ:**

1. Student.Client gửi yêu cầu HTTP đến Registration.Api.
2. Registration.Api kiểm tra thông tin sinh viên, học phần và tình trạng đăng ký trùng.
3. Registration.Api gọi CourseCapacity.GrpcService bằng gRPC để kiểm tra và giữ chỗ.
4. Khi đăng ký thành công, Registration.Api lưu thông tin đăng ký và gửi thông báo qua SignalR đến Client tương ứng.
5. Khi sinh viên hủy đăng ký, Registration.Api gọi gRPC để giải phóng chỗ và gửi thông báo cập nhật.

**Luồng xử lý thông điệp bất đồng bộ:**

1. Khi đăng ký hoặc hủy đăng ký thành công, Registration.Api tạo một đối tượng RegistrationEvent.
2. RabbitMqPublisher tuần tự hóa thông điệp thành JSON.
3. Registration.Api gửi thông điệp đến RabbitMQ Queue có tên `registration.events.queue`.
4. Registration.Worker đăng ký nhận thông điệp từ Queue.
5. Worker giải tuần tự hóa thông điệp, ghi nhận thông tin sự kiện và log kết quả xử lý.
6. Worker gửi ACK khi xử lý thành công hoặc NACK khi xảy ra lỗi.

### 3.3. Các mô hình giao tiếp được áp dụng

| Công nghệ | Mô hình                 | Mục đích                                                       |
| --------- | ----------------------- | -------------------------------------------------------------- |
| REST API  | Request - Response      | Trao đổi dữ liệu giữa Student.Client và Registration.Api.      |
| SignalR   | Real-time Communication | Gửi thông báo thay đổi trạng thái đăng ký đến sinh viên.       |
| gRPC      | Synchronous RPC         | Giao tiếp giữa Registration.Api và CourseCapacity.GrpcService. |
| RabbitMQ  | Asynchronous Messaging  | Gửi và nhận sự kiện đăng ký/hủy đăng ký thông qua Queue.       |

**Lưu ý:** Phiên bản hiện tại đã triển khai luồng Producer - Queue - Consumer cơ bản bằng RabbitMQ. Mô hình Pub/Sub với nhiều Consumer hoặc Fanout Exchange có thể được phát triển trong giai đoạn tiếp theo.

## 4. Cấu trúc dự án

```text
CourseRegistrationSystem/
│
├── src/
│   │
│   ├── Registration.Api/
│   │   ├── Hubs/
│   │   │   └── RegistrationHub.cs
│   │   ├── Messaging/
│   │   │   └── RabbitMqPublisher.cs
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
│   ├── CourseCapacity.GrpcService/
│   │   ├── Protos/
│   │   │   └── course_capacity.proto
│   │   ├── Services/
│   │   │   └── CourseCapacityService.cs
│   │   ├── Program.cs
│   │   └── CourseCapacity.GrpcService.csproj
│   │
│   ├── Messaging.Contracts/
│   │   ├── RegistrationEvent.cs
│   │   └── Messaging.Contracts.csproj
│   │
│   └── Registration.Worker/
│       ├── Messaging/
│       │   └── RegistrationConsumer.cs
│       ├── Properties/
│       │   └── launchSettings.json
│       ├── Program.cs
│       ├── appsettings.json
│       └── Registration.Worker.csproj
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
- Đồng bộ số lượng chỗ thông qua CourseCapacity.GrpcService.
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

### 5.5. RabbitMQ – Xử lý thông điệp bất đồng bộ

Tích hợp RabbitMQ nhằm tách việc phát hành sự kiện khỏi quá trình xử lý sự kiện đăng ký học phần.

**Các thành phần được triển khai:**

- **Messaging.Contracts:** Định nghĩa lớp RegistrationEvent, dùng chung giữa API và Worker.
- **RabbitMqPublisher:** Được tích hợp vào Registration.Api để gửi thông điệp khi sinh viên đăng ký hoặc hủy đăng ký thành công.
- **RabbitMQ Queue:** Sử dụng Queue `registration.events.queue` để tiếp nhận và lưu trữ thông điệp.
- **RegistrationConsumer:** Chạy nền bằng BackgroundService, nhận thông điệp từ Queue và ghi log quá trình xử lý.

**Cấu trúc RegistrationEvent:**

| Thuộc tính     | Kiểu dữ liệu | Ý nghĩa                               |
| -------------- | ------------ | ------------------------------------- |
| RegistrationId | int          | Mã lượt đăng ký.                      |
| StudentId      | int          | Mã sinh viên.                         |
| CourseId       | int          | Mã học phần.                          |
| EventType      | string       | Loại sự kiện.                         |
| OccurredAtUtc  | DateTime     | Thời điểm phát sinh sự kiện theo UTC. |

**Các loại sự kiện:**

| EventType    | Ý nghĩa                                    |
| ------------ | ------------------------------------------ |
| `Registered` | Sinh viên đăng ký học phần thành công.     |
| `Cancelled`  | Sinh viên hủy đăng ký học phần thành công. |

**Cơ chế xử lý thông điệp:**

- Thông điệp được tuần tự hóa thành JSON trước khi gửi.
- Queue được khai báo với thuộc tính durable.
- Thông điệp được cấu hình persistent.
- Worker nhận thông điệp với chế độ xác nhận thủ công (`autoAck: false`).
- Worker gửi ACK khi xử lý thành công.
- Worker gửi NACK với `requeue: false` khi xảy ra lỗi.

**Kết quả kiểm thử:**

Worker đã nhận và ghi log thành công hai loại sự kiện:

- `Registered`: Sinh viên đăng ký học phần.
- `Cancelled`: Sinh viên hủy đăng ký học phần.

**Giới hạn hiện tại:** Worker mới ghi log để minh họa quá trình nhận và xử lý thông điệp, chưa thực hiện cập nhật dữ liệu nghiệp vụ hoặc lưu lịch sử vào Database. Hệ thống cũng chưa triển khai Publisher Confirms, Dead Letter Queue hoặc cơ chế Outbox.

## 6. Hướng dẫn cài đặt và chạy dự án

### 6.1. Yêu cầu môi trường

- macOS, Windows hoặc Linux.
- .NET SDK 10.
- Docker Desktop hoặc Docker Engine.
- Visual Studio Code hoặc IDE hỗ trợ C#.
- Git.
- Terminal.

Kiểm tra phiên bản .NET:

```bash
dotnet --version
```

Kiểm tra Docker:

```bash
docker --version
```

### 6.2. Tải mã nguồn và build

```bash
git clone https://github.com/dtc245200141-dot/CourseRegistrationSystem.git

cd CourseRegistrationSystem

dotnet restore

dotnet build
```

### 6.3. Khởi động RabbitMQ

RabbitMQ được chạy bằng Docker Container.

Kiểm tra các container đang chạy:

```bash
docker ps
```

Nếu container `demo-rabbitmq` đã được tạo nhưng đang dừng:

```bash
docker start demo-rabbitmq
```

Nếu chưa có container, tạo mới bằng lệnh:

```bash
docker run -d \
  --name demo-rabbitmq \
  -p 5672:5672 \
  -p 15672:15672 \
  rabbitmq:3-management
```

Kiểm tra container:

```bash
docker ps
```

Truy cập RabbitMQ Management UI:

```text
http://localhost:15672
```

Thông tin đăng nhập mặc định trong môi trường thực hành:

- Username: `guest`
- Password: `guest`

Các cổng sử dụng:

| Cổng  | Chức năng                                   |
| ----- | ------------------------------------------- |
| 5672  | AMQP – Giao tiếp giữa ứng dụng và RabbitMQ. |
| 15672 | RabbitMQ Management UI.                     |

### 6.4. Khởi động CourseCapacity.GrpcService

Mở Terminal thứ nhất:

```bash
cd ~/CourseRegistrationSystem

dotnet run --project src/CourseCapacity.GrpcService
```

Dịch vụ gRPC sử dụng địa chỉ:

```text
http://localhost:5201
```

Giữ Terminal này hoạt động trong quá trình kiểm thử.

### 6.5. Khởi động Registration.Worker

Mở Terminal thứ hai:

```bash
cd ~/CourseRegistrationSystem

dotnet run --project src/Registration.Worker
```

Worker kết nối RabbitMQ tại `localhost:5672` và lắng nghe Queue:

```text
registration.events.queue
```

Khi nhận được thông điệp, Worker sẽ hiển thị thông tin sự kiện trong Terminal.

### 6.6. Khởi động Registration.Api

Mở Terminal thứ ba:

```bash
cd ~/CourseRegistrationSystem

dotnet run --project src/Registration.Api --urls http://localhost:5297
```

Registration.Api chạy tại:

```text
http://localhost:5297
```

API sử dụng địa chỉ gRPC `http://localhost:5201` và thông tin kết nối RabbitMQ được cấu hình trong `appsettings.json`.

### 6.7. Khởi động Student.Client

Mở Terminal thứ tư:

```bash
cd ~/CourseRegistrationSystem

dotnet run --project src/Student.Client
```

**Thứ tự khởi động khuyến nghị:**

1. Docker và RabbitMQ.
2. CourseCapacity.GrpcService.
3. Registration.Worker.
4. Registration.Api.
5. Student.Client.

Lưu ý:

- Giữ các Terminal của dịch vụ đang chạy trong quá trình kiểm thử.
- RabbitMQ phải hoạt động trước khi Worker có thể kết nối.
- API và Worker sử dụng cùng cấu hình Queue `registration.events.queue`.
- Nếu khởi động lại riêng một dịch vụ đang sử dụng dữ liệu In-memory, trạng thái giữa các dịch vụ có thể không còn đồng bộ.

## 7. Kiểm thử hệ thống

Có thể sử dụng Terminal và lệnh `curl` để kiểm thử REST API.

### 7.1. Lấy danh sách học phần

```bash
curl http://localhost:5297/courses
```

### 7.2. Xem chi tiết học phần

```bash
curl http://localhost:5297/courses/1
```

### 7.3. Đăng ký học phần

```bash
curl -i -X POST http://localhost:5297/registrations \
-H "Content-Type: application/json" \
-d '{"studentId":2001,"courseId":3}'
```

Nếu đăng ký thành công, API trả về thông tin lượt đăng ký. RabbitMqPublisher đồng thời phát hành sự kiện `Registered` đến RabbitMQ.

Quan sát Terminal đang chạy Registration.Worker để kiểm tra thông điệp được nhận.

### 7.4. Hủy đăng ký học phần

Sử dụng ID lượt đăng ký nhận được từ kết quả POST:

```bash
curl -i -X DELETE http://localhost:5297/registrations/1
```

Nếu hủy thành công, API phát hành sự kiện `Cancelled` đến RabbitMQ.

Quan sát Terminal Registration.Worker để kiểm tra thông điệp.

### 7.5. Xem danh sách học phần đã đăng ký

```bash
curl http://localhost:5297/students/2001/registrations
```

### 7.6. Kiểm tra RabbitMQ Management UI

Truy cập:

```text
http://localhost:15672
```

Đăng nhập bằng tài khoản thực hành `guest/guest`.

Tại giao diện quản lý RabbitMQ:

1. Chọn mục Queues and Streams.
2. Tìm Queue `registration.events.queue`.
3. Kiểm tra trạng thái Queue và số lượng thông điệp.
4. Quan sát thông điệp được Consumer nhận và xử lý.

Khi Worker đang hoạt động bình thường, thông điệp được nhận và ACK nên có thể không còn nằm trong Queue.

## 8. Dữ liệu và lưu trữ

Ở giai đoạn hiện tại, hệ thống sử dụng dữ liệu In-memory cho dữ liệu nghiệp vụ.

- Registration.Api lưu thông tin học phần và đăng ký trong bộ nhớ.
- CourseCapacity.GrpcService lưu thông tin sức chứa và danh sách sinh viên giữ chỗ trong bộ nhớ.
- Registration.Worker nhận và xử lý thông điệp từ RabbitMQ.
- RabbitMQ sử dụng Queue durable và thông điệp persistent để hỗ trợ lưu trữ thông điệp.
- Dữ liệu nghiệp vụ được khởi tạo lại khi tiến trình tương ứng khởi động lại.

**Hạn chế hiện tại:**

- Chưa tích hợp Database để lưu dữ liệu nghiệp vụ lâu dài.
- Trạng thái In-memory giữa Registration.Api và CourseCapacity.GrpcService không được chia sẻ trực tiếp.
- Khởi động lại riêng lẻ một dịch vụ có thể gây mất đồng bộ dữ liệu.
- Worker hiện mới ghi log, chưa lưu lịch sử sự kiện vào Database.
- Chưa triển khai cơ chế Outbox để đảm bảo đồng bộ giữa thay đổi dữ liệu nghiệp vụ và phát hành thông điệp.

Đây là những nội dung có thể tiếp tục cải thiện trong các giai đoạn tiếp theo.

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

### Tuần 5 – Tích hợp RabbitMQ xử lý thông điệp bất đồng bộ cho đề tài Hệ thống đăng ký học phần thời gian thực.

- Tạo project Messaging.Contracts để định nghĩa cấu trúc thông điệp dùng chung.
- Tạo project Registration.Worker để xử lý thông điệp chạy nền.
- Cài đặt RabbitMQ.Client cho Registration.Api và Registration.Worker.
- Xây dựng RabbitMqPublisher để gửi sự kiện đăng ký và hủy đăng ký.
- Khai báo Queue `registration.events.queue`.
- Xây dựng RegistrationConsumer để nhận thông điệp từ RabbitMQ.
- Sử dụng ACK và NACK để xác nhận kết quả xử lý thông điệp.
- Kiểm thử gửi và nhận sự kiện Registered, Cancelled.
- Build toàn bộ Solution thành công.

**Trạng thái:** Hoàn thành.

### Các giai đoạn tiếp theo

- **Tuần 6:** Phát triển cơ chế Pub/Sub với nhiều Consumer và xử lý sự kiện độc lập.
- **Tuần 7:** Phát triển Notification Service và Audit Worker.
- **Tuần 8:** Tích hợp Database và hoàn thiện cơ chế lưu trữ dữ liệu.
- **Tuần 9:** Đóng gói hệ thống bằng Docker Compose, kiểm thử tích hợp và hoàn thiện báo cáo.

_Kế hoạch các tuần tiếp theo có thể được điều chỉnh theo yêu cầu thực tế của đề tài và hướng dẫn của giảng viên._

## 10. Repository

GitHub: https://github.com/dtc245200141-dot/CourseRegistrationSystem
