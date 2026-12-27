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

Trong code hiện tại, `Product` và `Brand` dùng private setter. `IApplicationDbContext` cung cấp `Products` và `Brands`. Ví dụ variant trên hướng dẫn triển khai tính năng kế tiếp. Riêng `Status = Draft` hiện là giá trị mặc định, DTO tạo Product còn cho phép client gửi trạng thái khác.

## 2. Application — viết use case đọc và ghi

Chốt input, output, cách biểu diễn trường hợp không tìm thấy, dữ liệu cần tải và thời điểm gọi SaveChangesAsync. Application dùng LINQ qua interface của chính nó. Nếu đổi ORM, các query ở đây sẽ phải sửa.

**Đọc theo ID.** Đây là phần truy vấn trong `ProductService.GetByIdAsync`. Lọc theo khóa trước khi tạo projection. AutoMapper dùng cấu hình `Product → ProductDto` để EF Core tạo query. `SingleOrDefaultAsync` thực thi query và trả DTO hoặc null.

```csharp
var query = context.Products.AsNoTracking().Where(product => product.Id == id);
return await mapper.ProjectTo<ProductDto>(query).SingleOrDefaultAsync(cancellationToken);
```

**Sửa thông tin** — Hai service tải entity được context theo dõi và kiểm tra phiên bản. Mỗi thao tác ghi lấy một mốc UTC từ [TimeProviderExtensions](../src/CatalogHub.Application/Common/Time/TimeProviderExtensions.cs) với độ chính xác microsecond. [DomainGuard.RequiredUtc](../src/CatalogHub.Domain/Common/DomainGuard.cs) từ chối giá trị mặc định hoặc thời gian có `Kind` khác UTC. Entity chỉ đặt `UpdatedAt` khi có thay đổi

[SaveWithConcurrencyAsync](../src/CatalogHub.Application/Common/Persistence/DbContextExtensions.cs) gọi `SaveChangesAsync` và chuyển `DbUpdateConcurrencyException` thành `ChangeResult.VersionMismatch`. API trả `412` cả khi version đã cũ lúc đọc và khi một request khác ghi trước lúc lưu

## 3. Infrastructure — cấu hình lưu trữ và kiểm tra với PostgreSQL

Xác định kiểu cột, nullability, khóa, index, giá trị mặc định và constraint có liên quan. Nếu schema thay đổi, xem migration sinh ra và xác định phải làm gì với dữ liệu hiện có. Nếu chỉ thêm một điều kiện LINQ dùng cột sẵn có, có thể dùng ngay schema hiện tại.

**Ví dụ thật.** [ProductConfiguration](../src/CatalogHub.Infrastructure/Data/ProductConfiguration.cs) cấu hình lưu `ProductStatus` thành chuỗi dài tối đa 30 ký tự, mặc định `Draft`, và khai báo unique index cho `Product.Slug`. [BrandConfiguration](../src/CatalogHub.Infrastructure/Data/BrandConfiguration.cs) khai báo index riêng cho `Brand.Slug`. `AppDbContext` áp dụng hai configuration này. Infrastructure đăng ký Npgsql và ánh xạ `IApplicationDbContext` tới chính `AppDbContext` trong scope hiện tại.

**Áp dụng cho default variant.** Một FK đơn đến ID của variant chỉ xác nhận variant tồn tại. Khi cần bảo đảm quyền sở hữu ngay trong database, hãy thiết kế constraint phù hợp với quan hệ product–variant và kiểm tra trên PostgreSQL bằng cả cặp hợp lệ lẫn cặp sai. Test persistence nên đọc lại bằng context mới để tránh nhầm dữ liệu EF đang theo dõi với dữ liệu đã lưu.

## 4. API — xây hợp đồng có thể thử từ phía client

Chốt route, method, trường bắt buộc, định dạng JSON và kết quả HTTP cho từng trường hợp. Controller chuyển kết quả từ Application thành response. Validation trên DTO bảo vệ đầu vào HTTP. Với quy tắc phải đúng khi job hoặc import gọi trực tiếp service, kiểm tra thêm ở Application hoặc Domain.

**Bài thực hành qua Swagger.** Khởi động database, áp migration và chạy API theo [README](../README.md). Dùng JSON dưới đây làm body cho `POST /api/brands`. Xem [luồng Brand đầy đủ](brand-crud.md) để thử các trường hợp ghi đồng thời và xóa.

```json
{
  "name": "Acer",
  "slug": "acer"
}
```

| Thao tác | Kết quả mong đợi theo hợp đồng hiện tại |
| --- | --- |
| POST với body trên khi slug còn trống | 201 Created, body có ID và header Location trỏ đến Brand. |
| GET theo Location | 200 OK, đúng tên và slug. Sao chép header ETag, gồm cả dấu nháy kép. |
| PUT cùng ID, đổi name và gửi ETag trong header If-Match | 204 No Content. GET lại để kiểm tra tên mới, updatedAt và ETag mới. |
| GET với một GUID đúng định dạng nhưng chưa tồn tại | 404 Not Found. |
| POST thiếu name | 400 Bad Request từ bước kiểm tra input. |

### Thử Product với Brand vừa tạo

Dùng ID thật của Brand thay cho giá trị minh họa trong `POST /api/products`. Các trường chung nằm trong [ProductWriteDto](../src/CatalogHub.Application/DTOs/Products/ProductWriteDto.cs)

```json
{
  "brandId": "662de85a-27c2-4487-8eea-be6f3835f1e5",
  "name": "Acer Monitor",
  "slug": "acer-monitor"
}
```

1. POST trả `201`, `Location` và `ETag`. Khi bỏ qua `status`, Product ở trạng thái `Draft` và `publishedAt` là null
2. Dùng `PUT` đến `Location` với `If-Match` bằng ETag nhận được, giữ các trường trên và thêm `"status": "Published"`. PUT yêu cầu `status`, bỏ qua sẽ nhận `400`. Các trường tùy chọn bị bỏ qua sẽ nhận giá trị null
3. Sau `204`, GET lại theo `Location`. Kiểm tra `createdAt` giữ nguyên, `publishedAt` bằng `updatedAt` khi vừa chuyển sang Published và ETag đã đổi. PUT lại cùng dữ liệu với ETag hiện tại giữ nguyên phiên bản
4. Gọi `GET /api/products?search=acer&page=1&pageSize=20` để kiểm tra [kết quả phân trang](brand-crud.md#phân-trang-brand-và-product). Khi dọn dữ liệu, xóa Product trước rồi mới xóa Brand, mỗi DELETE dùng ETag của chính tài nguyên đó

## Khi nào có thể coi một tính năng đã triển khai đúng?

- **Domain:** kiểm tra trường hợp hợp lệ và bị từ chối bằng unit test. Xem lại các public setter hoặc mapping có thể bỏ qua quy tắc.
- **Application:** đối chiếu từng nhánh với yêu cầu. Ví dụ thiếu ID thì dừng trước khi ghi. Kiểm tra projection trả đủ các trường client cần.
- **Infrastructure:** chạy query và thao tác ghi trên PostgreSQL dành riêng cho test. Nếu thay schema, kiểm tra migration và constraint với dữ liệu đại diện.
- **API:** gọi endpoint với input hợp lệ, input sai và ID không tồn tại. Đối chiếu status, body, header và dữ liệu đọc lại.

## Bài thực hành P2 — Mô tả ETag và If-Match trong Swagger

Đây là hướng dẫn để tự triển khai ở API. Các đoạn mã dưới đây chưa được áp dụng vào source của dự án

Trong môi trường Development, [Program.cs](../src/CatalogHub.Api/Program.cs) xuất hai tài liệu. Swagger UI đọc `/swagger/v1/swagger.json` do Swashbuckle sinh ra. ASP.NET Core còn xuất `/openapi/v1.json`. Để hai tài liệu diễn tả cùng một hợp đồng, dùng chung logic cho [operation filter của Swashbuckle](https://github.com/domaindrivendev/Swashbuckle.AspNetCore/blob/master/docs/configure-and-customize-swaggergen.md#operation-filters) và [operation transformer của ASP.NET Core 10](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/openapi/customize-openapi?view=aspnetcore-10.0#use-operation-transformers)

### Bước 1 — Kiểm tra hợp đồng trước khi sửa

Mở [ApiRequestTests.cs](../tests/CatalogHub.Api.IntegrationTests/ApiRequestTests.cs). Test Swagger hiện kiểm tra sự hiện diện của header, các status code và giới hạn tìm kiếm. Để kiểm tra yêu cầu mới, sau khi lấy `collection` và `item`, thêm các assertion sau trước vòng lặp PUT và DELETE

```csharp
var created = collection.GetProperty("post").GetProperty("responses").GetProperty("201");
var detail = item.GetProperty("get").GetProperty("responses").GetProperty("200");
foreach (var response in new[] { created, detail })
{
    var etag = response.GetProperty("headers").GetProperty("ETag");
    Assert.Equal("string", etag.GetProperty("schema").GetProperty("type").GetString());
    Assert.True(etag.GetProperty("required").GetBoolean());
}
```

Trong vòng lặp, thay lời gọi `Assert.Single` kiểm tra header bằng đoạn sau để kiểm tra cả tính bắt buộc

```csharp
var header = Assert.Single(parameters.EnumerateArray(), p =>
    p.GetProperty("name").GetString() == "If-Match" &&
    p.GetProperty("in").GetString() == "header");
Assert.True(header.GetProperty("required").GetBoolean());
```

Chạy `dotnet test CatalogHub.slnx -c Release --no-restore --filter FullyQualifiedName~ApiRequestTests`. Các assertion mới sẽ phát hiện metadata còn thiếu ở cả Brand và Product

### Bước 2 — Viết một quy tắc dùng chung cho hai tài liệu

Tạo `src/CatalogHub.Api/Http/ConcurrencyOpenApi.cs`. Dự án đã có các package cần thiết. Mẫu này dùng namespace `Microsoft.OpenApi` của phiên bản đang khóa trong project

```csharp
using System.Globalization;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Mvc.ApiExplorer;
using Microsoft.OpenApi;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace CatalogHub.Api.Http;

[AttributeUsage(AttributeTargets.Method)]
internal sealed class ProducesETagAttribute(int statusCode) : Attribute
{
    public string Code { get; } = statusCode.ToString(CultureInfo.InvariantCulture);
}

internal sealed class ConcurrencyOpenApi : IOperationFilter
{
    public void Apply(OpenApiOperation operation, OperationFilterContext context)
        => Describe(operation, context.ApiDescription);

    public static void Describe(OpenApiOperation operation, ApiDescription api)
    {
        var header = operation.Parameters?.OfType<OpenApiParameter>()
            .SingleOrDefault(p => p.In == ParameterLocation.Header &&
                string.Equals(p.Name, EntityTag.IfMatchHeader, StringComparison.OrdinalIgnoreCase));

        if (header is not null && operation.Responses?.ContainsKey("428") == true)
        {
            header.Required = true;
            header.Description = "Send the current strong ETag including double quotes";
            header.Schema = new OpenApiSchema { Type = JsonSchemaType.String };
            header.Example = JsonValue.Create(EntityTag.Format(1));
        }

        var marker = api.ActionDescriptor.EndpointMetadata
            .OfType<ProducesETagAttribute>().SingleOrDefault();

        if (marker is null || operation.Responses?.TryGetValue(marker.Code, out var result) != true ||
            result is not OpenApiResponse response)
            return;

        response.Headers ??= new Dictionary<string, IOpenApiHeader>(StringComparer.OrdinalIgnoreCase);
        response.Headers["ETag"] = new OpenApiHeader
        {
            Required = true,
            Description = "Strong entity tag for the next conditional write",
            Schema = new OpenApiSchema { Type = JsonSchemaType.String },
            Example = JsonValue.Create(EntityTag.Format(1))
        };
    }
}
```

Quy tắc chỉnh trực tiếp tham số `If-Match` có sẵn khi operation khai báo cả header và response `428`, tránh tạo hai ô nhập trong Swagger UI. Để dùng lại cho endpoint khác, khai báo đủ hai metadata đó khi endpoint yêu cầu `If-Match` theo DD-005. Attribute `ProducesETag` chỉ định chính xác response nào có ETag, tránh gắn header cho mọi GET hoặc mọi POST trong dự án

### Bước 3 — Đánh dấu các action có trả ETag

Trong cả [BrandController](../src/CatalogHub.Api/Controllers/BrandController.cs) và [ProductController](../src/CatalogHub.Api/Controllers/ProductController.cs), giữ nguyên `ProducesResponseType` và thêm attribute tương ứng

| Action | Attribute cần thêm |
| --- | --- |
| `GetBrand`, `GetProduct` | `[ProducesETag(StatusCodes.Status200OK)]` |
| `CreateBrand`, `CreateProduct` | `[ProducesETag(StatusCodes.Status201Created)]` |

Không gắn attribute cho danh sách, PUT hay DELETE. Giữ `string? ifMatch` và `ValidateIfMatch` để request thiếu header đi đến nhánh `428`. Nếu thêm `[Required]` trực tiếp vào tham số, model validation có thể trả `400` trước khi action xử lý điều kiện thiếu header

### Bước 4 — Đăng ký trong Program.cs

Thêm `using CatalogHub.Api.Http;` và thay hai lời gọi `AddSwaggerGen()` và `AddOpenApi()` hiện có bằng đoạn sau. Giữ nguyên `UseSwagger`, `UseSwaggerUI` và `MapOpenApi` trong Development

```csharp
builder.Services.AddSwaggerGen(options =>
    options.OperationFilter<ConcurrencyOpenApi>());

builder.Services.AddOpenApi(options =>
{
    options.AddOperationTransformer((operation, context, _) =>
    {
        ConcurrencyOpenApi.Describe(operation, context.Description);
        return Task.CompletedTask;
    });
});
```

### Bước 5 — Kiểm tra lại

Chạy lại bộ test và mở cả hai tài liệu JSON. Với mỗi tài nguyên, kiểm tra các kết quả sau

| Operation | Metadata cần có |
| --- | --- |
| POST | `responses.201.headers.ETag` có schema string và ví dụ `"1"` bao gồm dấu nháy kép |
| GET theo ID | `responses.200.headers.ETag` có cùng định dạng |
| GET danh sách, response 404 | Không có header ETag |
| PUT, DELETE | Chỉ một tham số `If-Match` với `in: header`, `required: true`, response 204 không có body |

Dùng Bruno để thử request thiếu header vì Swagger UI có thể chặn ngay trên giao diện. Với ID tồn tại và body hợp lệ, bỏ header phải nhận `428`, gửi `1` thiếu dấu nháy kép phải nhận `400`, gửi ETag cũ sau khi thay đổi dữ liệu phải nhận `412`. Khi cập nhật thật, sao chép nguyên ETag mới nhất từ POST hoặc GET chi tiết
