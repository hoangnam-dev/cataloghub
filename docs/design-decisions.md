# Design Decisions

## DD-003: Use EF Core in Application

Status: Accepted

Domain entities enforce business rules. Application services use EF Core
through [IApplicationDbContext](../src/CatalogHub.Application/Interfaces/IApplicationDbContext.cs)
to query, project and save data. See [BrandService](../src/CatalogHub.Application/Services/BrandService.cs)
and [ProductService](../src/CatalogHub.Application/Services/ProductService.cs).
Keep AutoMapper profiles in Application and call domain methods explicitly for state changes.

Infrastructure implements the interface in [AppDbContext](../src/CatalogHub.Infrastructure/Data/AppDbContext.cs)
and owns Npgsql, entity configurations and migrations. The API registers these
services at startup. Preserve existing service entry points and HTTP contracts.

This follows [Jason Taylor's persistence decision](https://github.com/jasontaylordev/CleanArchitecture/blob/main/docs/decisions/ADR-001-Use-EFCore-In-Application-Layer.md).
Application depends on EF Core, so replacing the ORM would require changes to its services.

The [Brand CRUD implementation notes](brand-crud.md) document how DD-003 is
applied to Brand, including database constraints, concurrency and upgrade steps.

## DD-004: Unique slugs per table

Status: Accepted (2026-12-19)

Each table with a string `Slug` must enforce uniqueness in the database.
Two Products cannot share a slug, even across Brands. A Brand and a Product
can share a slug. Existing PostgreSQL comparison rules still apply.

Declare the unique index explicitly in each entity configuration so that
changes to one mapping stay local. [BrandConfiguration](../src/CatalogHub.Infrastructure/Data/BrandConfiguration.cs)
and [ProductConfiguration](../src/CatalogHub.Infrastructure/Data/ProductConfiguration.cs)
each use `HasIndex(...).IsUnique()`. [SlugModelTests](../tests/CatalogHub.Api.IntegrationTests/SlugModelTests.cs)
checks the model for omissions without modifying it. Include the generated
index in the migration for each new entity.

[DatabaseExceptionMapper](../src/CatalogHub.Infrastructure/Data/DatabaseExceptionMapper.cs)
checks the failed table and index against EF metadata before reporting a
duplicate slug. Preserve unrecognized database exceptions for diagnostics.
See the [upgrade procedure](brand-crud.md#kiểm-tra-slug-sản-phẩm).

## DD-005: Application-managed versions for Brand and Product

Status: Accepted (2026-12-20). Database mapping and both HTTP APIs implemented

Two editors can load the same form and save it minutes apart. The second
save can overwrite the first editor's changes even when the requests never
overlap. Use optimistic concurrency for Brand and Product updates and deletes.

Keep DD-003. PostgreSQL manages `xmin` automatically, but the original mapping
carried its `uint` representation into Brand, service contracts and HTTP
validation. An application-managed version keeps those contracts stable
when the database provider changes.

- Give each entity a `long Version` stored in its own `BIGINT NOT NULL DEFAULT 1`
  column. Infrastructure configures `.IsConcurrencyToken()` per entity and
  increments the version once per persisted change. A no-op keeps its ETag.
- Return a strong `ETag` on creation and detail reads. Require `If-Match` on
  PUT and DELETE. Clients treat the tag as opaque. Check the client's version
  against the loaded row, then let EF Core include the original version in
  the write predicate to catch changes between the read and the write.
  Return `412` for a stale tag or a concurrency conflict, `428` for a missing
  precondition and `400` for malformed input.
- Writers that bypass tracked saves, including raw SQL and `ExecuteUpdate`,
  must maintain the version themselves. Conditional writes must check the
  expected version and the affected row count.

**Rollout.** [ApplicationManagedVersions](brand-crud.md#nâng-cấp-version) adds
both columns and leaves the PostgreSQL system column untouched. Existing
Brands start at 4294967296, above all previously issued 32-bit tags. Existing
Products and new rows start at 1

[BrandController](../src/CatalogHub.Api/Controllers/BrandController.cs) and
[ProductController](../src/CatalogHub.Api/Controllers/ProductController.cs)
apply the same HTTP contract at `/api/brands` and `/api/products`.
POST returns `201` with `Location` and `ETag`. GET by ID returns `200` with
`ETag`. PUT and DELETE return `204` without a body on success. After PUT,
read the resource again to obtain its current ETag. The version is absent
from the JSON payload. The integration tests exercise both controllers
through [BrandApiTests](../tests/CatalogHub.Api.IntegrationTests/BrandApiTests.cs)
and [ProductApiTests](../tests/CatalogHub.Api.IntegrationTests/ProductApiTests.cs)

## Decision history

DD-001 (layered architecture) was superseded by DD-002 (custom repositories).
DD-003 superseded DD-002 and is the current persistence decision.
