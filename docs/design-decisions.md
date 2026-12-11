# Design Decisions

## DD-001: Architecture

Status: Superseded by DD-002

- Use Layered Architecture.
- Avoid unnecessary abstractions.
- Do not introduce additional layers without justification.

## DD-002: Clean Architecture with repositories

Status: Superseded by DD-003

Domain owns product state and business rules. Application owns use cases and
the persistence contracts they consume (`IProductRepository` and `IUnitOfWork`).
Infrastructure implements those contracts with EF Core and PostgreSQL. Api
handles HTTP and wires the implementations into dependency injection at startup.

This keeps persistence details outside the use cases. Repositories add a
contract to maintain, so add operations when a use case needs them. Keep
AutoMapper profiles for application DTOs in Application. When a state change
has a domain rule, invoke the domain behavior explicitly.

## DD-003: Use EF Core in Application

Status: Accepted

Follow [Jason Taylor's persistence decision](https://github.com/jasontaylordev/CleanArchitecture/blob/main/docs/decisions/ADR-001-Use-EFCore-In-Application-Layer.md).
Application owns IApplicationDbContext and expresses queries, projections and writes in ProductService.
Infrastructure implements the interface and owns Npgsql, entity mapping and migrations.
This removes the CRUD repository and unit-of-work wrappers. Replacing EF Core would require changes to Application.
Keep the existing service entry points, AutoMapper profiles and HTTP contracts.
