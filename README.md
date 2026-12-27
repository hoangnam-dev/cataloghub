# CatalogHub

## Kiến trúc

CatalogHub dùng Clean Architecture theo [DD-003](docs/design-decisions.md#dd-003-use-ef-core-in-application).
Service trong Application truy vấn và lưu dữ liệu bằng EF Core qua `IApplicationDbContext`.
Infrastructure triển khai `AppDbContext`, cấu hình entity và quản lý migration PostgreSQL.
Xem [hướng dẫn triển khai theo từng layer](docs/huong-dan-theo-layer.md).

[CRUD Brand](docs/brand-crud.md) có ví dụ gọi API, cách dùng `ETag` và hướng dẫn kiểm thử.
Nếu database đã có Product, hãy [kiểm tra Brand và slug trùng](docs/brand-crud.md#nâng-cấp-database) trước khi chạy trọn bộ migration.
Các endpoint ghi chưa có authentication và authorization, chỉ nên mở trong môi trường được kiểm soát.

## Công nghệ

| Thành phần | Phiên bản cấu hình |
| --- | --- |
| .NET SDK | 11.0.100 (`global.json`) |
| .NET / ASP.NET Core | 10.0 (`net10.0`) |
| Entity Framework Core / dotnet-ef | 10.0.15 |
| Npgsql.EntityFrameworkCore.PostgreSQL | 10.0.4 |
| PostgreSQL | Image `postgres:17` |
| Serilog.AspNetCore | 10.0.0 |
| Serilog.Sinks.Seq | 9.0.0 |
| Seq | Image `datalust/seq:2026.1` |
| Swashbuckle.AspNetCore | 10.3.1 |

## Chạy dự án

Cần .NET SDK theo `global.json`, ASP.NET Core Runtime 10, PowerShell và Docker Desktop đang chạy Linux containers.

Thiết lập lần đầu:

1. Nếu chưa có `.env`, sao chép từ `.env.example` và điền `POSTGRES_PASSWORD`.
2. Cấu hình `ConnectionStrings:DefaultConnection` cho API khớp PostgreSQL trong `.env`. Có thể đặt trong `appsettings.json`, User Secrets hoặc biến môi trường `ConnectionStrings__DefaultConnection`. User Secrets không bắt buộc; nên dùng để tránh đưa mật khẩu vào Git.

Nếu chọn User Secrets: trong Visual Studio, nhấp phải `CatalogHub.Api` → **Manage User Secrets**, rồi thêm hoặc cập nhật mẫu sau trong `secrets.json`. Thay `YOUR_LOCAL_PASSWORD`, Database, Username và Port cho khớp `.env`; cổng Seq phải khớp `SEQ_PORT`.

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Host=127.0.0.1;Port=55432;Database=cataloghub;Username=cataloghub;Password=YOUR_LOCAL_PASSWORD"
  },
  "Seq": {
    "ServerUrl": "http://localhost:5341"
  }
}
```

`.env` dành cho Docker Compose; API không tự đọc tệp này. Khi chạy Development, thứ tự ưu tiên từ cao xuống thấp là: biến môi trường → User Secrets → `appsettings.Development.json` → `appsettings.json` (nếu không truyền tham số cấu hình qua dòng lệnh). Đã có chuỗi kết nối hợp lệ thì không cần khai báo lại ở nguồn khác.

Chạy từ thư mục chứa `CatalogHub.slnx`:

```powershell
dotnet tool restore --configfile NuGet.Config
dotnet restore CatalogHub.slnx --locked-mode --configfile NuGet.Config
docker compose up -d --wait
dotnet ef database update --project src/CatalogHub.Infrastructure --startup-project src/CatalogHub.Api --context AppDbContext -- --environment Development
dotnet dev-certs https --trust
dotnet run --project src/CatalogHub.Api --launch-profile https
```

Nếu dùng Visual Studio, sau bước thiết lập và migration, chọn `CatalogHub.Api` làm Startup Project và chạy profile `https`.

| Dịch vụ | Địa chỉ mặc định |
| --- | --- |
| API | https://localhost:7181 |
| Swagger | https://localhost:7181/swagger |
| PostgreSQL | `127.0.0.1:55432` |
| Seq | http://localhost:5341 |

Các lần chạy sau:

```powershell
docker compose up -d --wait
dotnet run --project src/CatalogHub.Api --launch-profile https
```

Dừng PostgreSQL và Seq, giữ dữ liệu:

```powershell
docker compose stop
```

Không đưa `.env` hoặc mật khẩu vào Git. Khi đổi thông tin kết nối, cập nhật nguồn cấu hình API đang dùng. Đổi mật khẩu trong `.env` không tự đổi mật khẩu của PostgreSQL đã khởi tạo. Cấu hình Compose hiện tại chỉ dành cho phát triển cục bộ.
