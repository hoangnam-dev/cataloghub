# Triển khai một tính năng theo từng layer trong CatalogHub

Hãy bắt đầu bằng một thao tác người dùng muốn thực hiện. Với “đổi tên sản phẩm”, cần biết client gửi gì, ai được đổi, tên hợp lệ là gì và kết quả khi ID không tồn tại. Câu trả lời cho biết cần sửa những layer nào. Một query mới dùng các cột hiện có thường chỉ cần thay đổi Application và API.

| Layer | Câu hỏi cần trả lời | Đọc code ở đâu? |
| --- | --- | --- |
| Domain | Điều gì phải đúng với sản phẩm dù thay đổi đến từ API, import hay job? | [Product](../src/CatalogHub.Domain/Entities/Product.cs), [ProductStatus](../src/CatalogHub.Domain/Enums/ProductStatus.cs) |
| Application | Để hoàn thành một yêu cầu, cần lấy gì, thay đổi gì, lưu lúc nào và trả kết quả gì? | [ProductService](../src/CatalogHub.Application/Services/ProductService.cs), [IApplicationDbContext](../src/CatalogHub.Application/Interfaces/IApplicationDbContext.cs), [ProductProfile](../src/CatalogHub.Application/Mappings/ProductProfile.cs) |
| Infrastructure | EF Core và PostgreSQL biểu diễn dữ liệu, ràng buộc và thực thi truy vấn thế nào? | [AppDbContext](../src/CatalogHub.Infrastructure/Data/AppDbContext.cs), [đăng ký DI](../src/CatalogHub.Infrastructure/DependencyInjection.cs) |
| API | Client gọi route nào, gửi JSON nào, nhận status, header và body gì? | [ProductController](../src/CatalogHub.Api/Controllers/ProductController.cs), [Program](../src/CatalogHub.Api/Program.cs) |

Khi chạy, controller gọi service, service dùng context, context truy cập PostgreSQL. Khi biên dịch, Application tham chiếu Domain và EF Core. Interface của context nằm ở Application. Infrastructure tham chiếu Application để triển khai interface đó. API nối hai bên tại startup. [Quyết định kiến trúc](design-decisions.md)

## 1. Domain — xác định quy tắc và đường thay đổi trạng thái

Viết quy tắc thành một câu có thể kiểm chứng. Xác định entity sở hữu quyết định, dữ liệu cần để kiểm tra, trạng thái trước và sau thao tác, kết quả khi điều kiện bị vi phạm.

**Ví dụ trong thiết kế catalog.** Tài liệu nghiệp vụ Product Catalog ở mục mô tả quan hệ giữa Product và Variant nêu rằng default variant phải thuộc chính sản phẩm. Giả sử sản phẩm A chọn một variant thuộc sản phẩm B. Cả hai ID đều có thật, nhưng lựa chọn vẫn sai. Khi triển khai tính năng này, Application tải sản phẩm và variant. Hành vi Domain như `product.SetDefaultVariant(variant)` kiểm tra `variant.ProductId == product.Id` trước khi đổi `DefaultVariantId`. Phải rà cả mapping từ DTO để mọi đường ghi đều tuân thủ quy tắc. Unit test dùng A, B và variant của B, kiểm tra thao tác bị từ chối và default variant cũ được giữ nguyên.

Trong code hiện tại, `Product` có các public setter, còn `IApplicationDbContext` chỉ có `Products`. Ví dụ variant trên hướng dẫn triển khai tính năng kế tiếp. Riêng `Status = Draft` hiện là giá trị mặc định; DTO tạo mới còn cho phép client gửi trạng thái khác. Muốn bắt buộc một trạng thái khởi tạo, cần chốt yêu cầu rồi bảo vệ cả đường tạo và đường cập nhật.

## 2. Application — viết use case đọc và ghi

Chốt input, output, cách biểu diễn trường hợp không tìm thấy, dữ liệu cần tải và thời điểm gọi SaveChangesAsync. Application dùng LINQ qua interface của chính nó. Nếu đổi ORM, các query ở đây sẽ phải sửa.

**Đọc theo ID.** Đây là phần truy vấn trong `ProductService.GetByIdAsync`. Lọc theo khóa trước khi tạo projection. AutoMapper dùng cấu hình `Product → ProductDto` để EF Core tạo query. `SingleOrDefaultAsync` thực thi query và trả DTO hoặc null.

```csharp
var query = context.Products.AsNoTracking().Where(product => product.Id == id);
return await mapper.ProjectTo<ProductDto>(query).SingleOrDefaultAsync();
```

**Sửa thông tin.** `UpdateAsync` tải một entity được context theo dõi. Nếu thiếu ID, service trả false. Nếu tìm thấy, service map DTO lên entity, gán UpdatedAt rồi gọi SaveChangesAsync. Khi thêm hành vi có quy tắc như chọn default variant, gọi hành vi đó rõ ràng trong service và loại thuộc tính tương ứng khỏi mapping tự động. Một query đọc DTO và một thao tác ghi entity vì vậy cần hai cách lấy dữ liệu khác nhau.

## 3. Infrastructure — cấu hình lưu trữ và kiểm tra với PostgreSQL

Xác định kiểu cột, nullability, khóa, index, giá trị mặc định và constraint có liên quan. Nếu schema thay đổi, xem migration sinh ra và xác định phải làm gì với dữ liệu hiện có. Nếu chỉ thêm một điều kiện LINQ dùng cột sẵn có, có thể dùng ngay schema hiện tại.

**Ví dụ thật.** Application làm việc với enum ProductStatus. AppDbContext cấu hình lưu Status thành chuỗi, độ dài tối đa 30, mặc định Draft. Infrastructure đăng ký Npgsql và ánh xạ IApplicationDbContext tới chính AppDbContext trong scope hiện tại. Nhờ đó entity được tải và lưu bởi cùng một context.

**Áp dụng cho default variant.** Một FK đơn đến ID của variant chỉ xác nhận variant tồn tại. Khi cần bảo đảm quyền sở hữu ngay trong database, hãy thiết kế constraint phù hợp với quan hệ product–variant và kiểm tra trên PostgreSQL bằng cả cặp hợp lệ lẫn cặp sai. Test persistence nên đọc lại bằng context mới để tránh nhầm dữ liệu EF đang theo dõi với dữ liệu đã lưu.

## 4. API — xây hợp đồng có thể thử từ phía client

Chốt route, method, trường bắt buộc, định dạng JSON và kết quả HTTP cho từng trường hợp. Controller chuyển kết quả từ Application thành response. Validation trên DTO bảo vệ đầu vào HTTP. Với quy tắc phải đúng khi job hoặc import gọi trực tiếp service, kiểm tra thêm ở Application hoặc Domain.

**Bài thực hành qua Swagger.** Khởi động database, áp migration và chạy API theo [README](../README.md). Dùng JSON dưới đây làm body cho `POST /api/Product`.

```json
{
  "brandId": "0e1d781b-bf0b-4e1a-b98e-e085c28d78c1",
  "name": "Bàn phím K2",
  "slug": "ban-phim-k2"
}
```

| Thao tác | Kết quả mong đợi theo hợp đồng hiện tại |
| --- | --- |
| POST với body trên | 201 Created, body có ID và header Location trỏ đến sản phẩm. |
| GET theo Location | 200 OK, đúng tên, slug và trạng thái mặc định Draft. |
| PUT cùng ID, dùng body trên, đổi name và bổ sung `"status": "Draft"` | 204 No Content. GET lại để kiểm tra tên mới và updatedAt. DTO cập nhật yêu cầu status. |
| GET với một GUID đúng định dạng nhưng chưa tồn tại | 404 Not Found. |
| POST thiếu name | 400 Bad Request từ bước kiểm tra input. |

## Khi nào có thể coi một tính năng đã triển khai đúng?

- **Domain:** kiểm tra trường hợp hợp lệ và bị từ chối bằng unit test. Xem lại các public setter hoặc mapping có thể bỏ qua quy tắc.
- **Application:** đối chiếu từng nhánh với yêu cầu. Ví dụ thiếu ID thì dừng trước khi ghi. Kiểm tra projection trả đủ các trường client cần.
- **Infrastructure:** chạy query và thao tác ghi trên PostgreSQL dành riêng cho test. Nếu thay schema, kiểm tra migration và constraint với dữ liệu đại diện.
- **API:** gọi endpoint với input hợp lệ, input sai và ID không tồn tại. Đối chiếu status, body, header và dữ liệu đọc lại.
