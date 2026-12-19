# COURSE REGISTRATION SYSTEM

## 1. Tổng quan

Hệ thống đăng ký học phần thời gian thực (Real-time Course Registration System) được xây dựng bằng C# và .NET 10 trong khuôn khổ môn học **Phát triển ứng dụng phân tán**.

Hệ thống áp dụng nhiều mô hình giao tiếp trong kiến trúc ứng dụng phân tán:

- REST API: Giao tiếp giữa Student.Client và Registration.Api.
- SignalR: Gửi thông báo thay đổi trạng thái đăng ký theo thời gian thực.
- gRPC: Giao tiếp đồng bộ giữa Registration.Api và CourseCapacity.GrpcService.
- RabbitMQ: Trao đổi thông điệp bất đồng bộ giữa Registration.Api và Registration.Worker.

## 2. Kiến trúc hệ thống hiện tại

### 2.1. Sơ đồ tổng quan

```mermaid
flowchart TD
    SC[Student.Client]
    API[Registration.Api]
    GRPC[CourseCapacity.GrpcService]
    HUB[RegistrationHub]
    MQ[(RabbitMQ<br/>registration.events.queue)]
    WORKER[Registration.Worker]
    CONTRACT[Messaging.Contracts]

    SC -->|REST API| API
    API -->|gRPC| GRPC
    API -->|SignalR| SC
    API -->|Publish RegistrationEvent| MQ
    MQ -->|Consume Message| WORKER

    CONTRACT -.->|Shared Event Contract| API
    CONTRACT -.->|Shared Event Contract| WORKER

    API --- HUB
```

### 2.2. Vai trò các thành phần

| Thành phần                 | Vai trò                                                                                  |
| -------------------------- | ---------------------------------------------------------------------------------------- |
| Student.Client             | Gửi yêu cầu đăng ký/hủy đăng ký và nhận thông báo thời gian thực.                        |
| Registration.Api           | Tiếp nhận yêu cầu, xử lý nghiệp vụ, gọi gRPC, gửi SignalR và phát hành sự kiện RabbitMQ. |
| CourseCapacity.GrpcService | Kiểm tra sức chứa, giữ chỗ và giải phóng chỗ học phần.                                   |
| RegistrationHub            | Quản lý kết nối SignalR và gửi thông báo đến sinh viên.                                  |
| Messaging.Contracts        | Định nghĩa cấu trúc RegistrationEvent dùng chung.                                        |
| RabbitMqPublisher          | Gửi thông điệp JSON từ Registration.Api đến RabbitMQ.                                    |
| RabbitMQ                   | Tiếp nhận và phân phối thông điệp thông qua Queue.                                       |
| RegistrationConsumer       | Nhận, giải tuần tự hóa và xử lý thông điệp trong Worker.                                 |

## 3. Các luồng giao tiếp

### 3.1. Luồng đăng ký học phần

1. Student.Client gửi yêu cầu đăng ký đến Registration.Api bằng HTTP POST.
2. Registration.Api kiểm tra thông tin sinh viên, học phần và điều kiện đăng ký.
3. Registration.Api gọi CourseCapacity.GrpcService thông qua gRPC để kiểm tra và giữ chỗ.
4. Nếu đăng ký thành công, Registration.Api lưu thông tin đăng ký.
5. Registration.Api gửi thông báo thời gian thực qua SignalR.
6. Registration.Api tạo RegistrationEvent với EventType là `Registered`.
7. RabbitMqPublisher tuần tự hóa sự kiện thành JSON và gửi đến RabbitMQ Queue.
8. Registration.Worker nhận thông điệp, giải tuần tự hóa và ghi log kết quả xử lý.

### 3.2. Luồng hủy đăng ký học phần

1. Student.Client gửi yêu cầu hủy đăng ký đến Registration.Api bằng HTTP DELETE.
2. Registration.Api xác định lượt đăng ký cần hủy.
3. Registration.Api gọi CourseCapacity.GrpcService để giải phóng chỗ.
4. Nếu giải phóng chỗ thành công, Registration.Api xóa thông tin đăng ký.
5. Registration.Api gửi thông báo cập nhật qua SignalR.
6. Registration.Api tạo RegistrationEvent với EventType là `Cancelled`.
7. RabbitMqPublisher gửi sự kiện đến RabbitMQ Queue.
8. Registration.Worker nhận và ghi log quá trình xử lý.

### 3.3. Luồng xử lý thông điệp RabbitMQ

```mermaid
flowchart TD
    A[Registration.Api] --> B[Tạo RegistrationEvent]
    B --> C[Chuyển đổi thành JSON]
    C --> D[RabbitMqPublisher]
    D --> E[(RabbitMQ Queue)]
    E --> F[RegistrationConsumer]
    F --> G[Deserialize JSON]
    G --> H{Xử lý thành công?}
    H -->|Có| I[ACK]
    H -->|Không| J[NACK - Không đưa lại Queue]
```

Queue được khai báo với thuộc tính durable và thông điệp được cấu hình persistent.

Worker sử dụng chế độ xác nhận thủ công:

- ACK: Xác nhận thông điệp đã được xử lý thành công.
- NACK: Từ chối xác nhận khi xử lý xảy ra lỗi; cấu hình hiện tại sử dụng `requeue: false`.

## 4. Công nghệ sử dụng

| Công nghệ                | Mục đích                                     |
| ------------------------ | -------------------------------------------- |
| C# / .NET 10             | Phát triển các thành phần hệ thống.          |
| ASP.NET Core Minimal API | Xây dựng REST API.                           |
| HttpClient               | Gửi yêu cầu HTTP từ Client đến API.          |
| SignalR                  | Giao tiếp thời gian thực.                    |
| gRPC                     | Giao tiếp giữa các dịch vụ.                  |
| Protocol Buffers         | Định nghĩa hợp đồng gRPC.                    |
| RabbitMQ                 | Message Broker xử lý thông điệp bất đồng bộ. |
| RabbitMQ.Client          | Kết nối và trao đổi thông điệp với RabbitMQ. |
| BackgroundService        | Chạy Consumer dưới dạng Worker nền.          |
| System.Text.Json         | Tuần tự hóa và giải tuần tự hóa JSON.        |
| Docker                   | Chạy RabbitMQ Container.                     |
| Git / GitHub             | Quản lý mã nguồn.                            |

## 5. Cấu trúc các project

```text
CourseRegistrationSystem/
│
├── src/
│   ├── Registration.Api/
│   │   ├── Hubs/
│   │   │   └── RegistrationHub.cs
│   │   ├── Messaging/
│   │   │   └── RabbitMqPublisher.cs
│   │   ├── Models/
│   │   ├── Program.cs
│   │   └── appsettings.json
│   │
│   ├── Student.Client/
│   │
│   ├── CourseCapacity.GrpcService/
│   │   ├── Protos/
│   │   │   └── course_capacity.proto
│   │   ├── Services/
│   │   │   └── CourseCapacityService.cs
│   │   └── Program.cs
│   │
│   ├── Messaging.Contracts/
│   │   └── RegistrationEvent.cs
│   │
│   └── Registration.Worker/
│       ├── Messaging/
│       │   └── RegistrationConsumer.cs
│       ├── Program.cs
│       └── appsettings.json
│
├── docs/
│   └── architecture.md
│
├── CourseRegistrationSystem.slnx
└── README.md
```

## 6. Cấu trúc thông điệp

Các sự kiện được định nghĩa trong project Messaging.Contracts thông qua lớp `RegistrationEvent`.

| Thuộc tính     | Kiểu dữ liệu | Ý nghĩa                               |
| -------------- | ------------ | ------------------------------------- |
| RegistrationId | int          | Mã lượt đăng ký.                      |
| StudentId      | int          | Mã sinh viên.                         |
| CourseId       | int          | Mã học phần.                          |
| EventType      | string       | Loại sự kiện.                         |
| OccurredAtUtc  | DateTime     | Thời điểm phát sinh sự kiện theo UTC. |

Các loại sự kiện hiện tại:

- `Registered`: Đăng ký học phần thành công.
- `Cancelled`: Hủy đăng ký học phần thành công.

## 7. Cấu hình dịch vụ

| Thành phần                 | Địa chỉ / cấu hình          |
| -------------------------- | --------------------------- |
| Registration.Api           | `http://localhost:5297`     |
| CourseCapacity.GrpcService | `http://localhost:5201`     |
| RabbitMQ AMQP              | `localhost:5672`            |
| RabbitMQ Management UI     | `http://localhost:15672`    |
| RabbitMQ Queue             | `registration.events.queue` |

RabbitMQ được chạy bằng Docker Container có tên `demo-rabbitmq`.

## 8. Trạng thái triển khai

| Giai đoạn | Nội dung                                      | Trạng thái |
| --------- | --------------------------------------------- | ---------- |
| Tuần 1    | Khởi tạo Solution, Client và API              | Hoàn thành |
| Tuần 2    | Xây dựng RESTful API                          | Hoàn thành |
| Tuần 3    | Tích hợp SignalR                              | Hoàn thành |
| Tuần 4    | Tích hợp gRPC quản lý sức chứa                | Hoàn thành |
| Tuần 5    | Tích hợp RabbitMQ Producer - Queue - Consumer | Hoàn thành |

## 9. Hạn chế và hướng phát triển

### Hạn chế hiện tại

- Dữ liệu nghiệp vụ đang sử dụng In-memory, chưa được lưu trữ lâu dài bằng Database.
- Registration.Api và CourseCapacity.GrpcService quản lý trạng thái In-memory riêng biệt.
- Registration.Worker hiện mới ghi log kết quả nhận và xử lý sự kiện.
- Chưa triển khai Publisher Confirms, Dead Letter Queue và Outbox Pattern.
- Chưa triển khai nhiều Consumer hoặc Fanout Exchange để xây dựng Pub/Sub hoàn chỉnh.

### Hướng phát triển

- Xây dựng Pub/Sub với nhiều Consumer độc lập.
- Phát triển Notification Service để xử lý thông báo.
- Phát triển Audit Worker để lưu lịch sử sự kiện.
- Tích hợp Database để lưu trữ dữ liệu lâu dài.
- Sử dụng Docker Compose để triển khai toàn bộ hệ thống.
- Bổ sung kiểm thử tích hợp và hoàn thiện báo cáo.

## 10. Repository

GitHub: https://github.com/dtc245200141-dot/CourseRegistrationSystem
