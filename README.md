# Course Registration System

## 1. Giới thiệu

Hệ thống đăng ký học phần thời gian thực.

Dự án được xây dựng bằng C# và .NET 10,
áp dụng các mô hình giao tiếp trong ứng dụng phân tán.

## 2. Công nghệ

- C#
- .NET 10
- ASP.NET Core Minimal API
- HttpClient
- SignalR
- gRPC
- RabbitMQ
- Docker

## 3. Cấu trúc dự án

- src/Registration.Api: API đăng ký học phần.
- src/Student.Client: Ứng dụng Client.
- docs: Tài liệu và sơ đồ kiến trúc.

## 4. Chạy dự án

### Chạy API

dotnet run --project src/Registration.Api --urls http://localhost:5000

### Chạy Client

dotnet run --project src/Student.Client

## 5. Trạng thái

Tuần 1: Khởi tạo Solution và hai Project,
xây dựng giao tiếp HTTP cơ bản giữa Client và API.
