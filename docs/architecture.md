# COURSE REGISTRATION SYSTEM

## 1. Tổng quan

Hệ thống đăng ký học phần thời gian thực.

## 2. Kiến trúc dự kiến

Student Client
|
| REST API
v
Registration API
|
| gRPC
v
Course Capacity Service
|
v
Database

Registration API
|
| RabbitMQ
v
Notification Service
|
| SignalR
v
Student Client

RabbitMQ
|
v
Audit Worker

## 3. Công nghệ dự kiến

- C#
- .NET 10
- ASP.NET Core Minimal API
- HttpClient
- SignalR
- gRPC
- RabbitMQ
- Database
- Docker
- GitHub

## 4. Chức năng chính

- Tra cứu lớp học phần.
- Xem số chỗ còn lại.
- Đăng ký học phần.
- Hủy đăng ký.
- Ngăn đăng ký trùng.
- Từ chối đăng ký khi lớp đầy.
- Nhận thông báo số chỗ theo thời gian thực.
- Lưu lịch sử thay đổi đăng ký.
