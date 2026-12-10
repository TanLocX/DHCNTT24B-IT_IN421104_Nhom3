# ReMarket – Chợ đồ cũ sinh viên (IN4211 – ĐT20)

Hệ thống REST API chợ đồ cũ sinh viên xây dựng trên **.NET 10** theo kiến trúc **Clean Architecture (4 tầng)**:
- `ReMarket.Domain`: Entities, Enums, Repository & UnitOfWork abstractions
- `ReMarket.Application`: Services, Commands/Queries, DTOs, Business Rules
- `ReMarket.Infrastructure`: EF Core (PostgreSQL / InMemory), Dapper, Argon2id, JWT, HMAC QR
- `ReMarket.API`: Thin Controllers, Swagger, GlobalExceptionHandler, Serilog
- `ReMarket.Tests`: Unit Tests (xUnit + Moq) & Integration Tests
