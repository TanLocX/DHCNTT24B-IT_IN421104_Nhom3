# ReMarket – Chợ đồ cũ sinh viên (IN4211 – ĐT20)

Hệ thống REST API chợ đồ cũ sinh viên xây dựng trên **.NET 10** theo kiến trúc **Clean Architecture (4 tầng)**: `ReMarket.Domain`, `ReMarket.Application`, `ReMarket.Infrastructure`, `ReMarket.API` và `ReMarket.Tests`.

---

## 1. Bảng phân chia công việc (Nhóm 3 thành viên)

| Thành viên | Nhánh Git | Đợt | Nhiệm vụ chính | Commit | Trạng thái |
|---|---|---:|---|---:|---|
| **Tấn Lộc** *(TV1 – Nhóm trưởng)* | `feature/project-structure` | — | Khởi tạo solution 5 project Clean Architecture | 1 | Đã xong (PR #1) |
| **Tấn Lộc** *(TV1)* | `feature/setup-skeleton` | — | NuGet, Enums, 7 Entities khung, `ReMarketDbContext`, `EfUnitOfWork`, `GlobalExceptionHandler`, `/healthz` | 5 | Đã xong (PR #2) |
| **Tấn Lộc** *(TV1)* | `feature/auth-security` | 1 | Argon2id, JWT HS256, Refresh Token Rotation/Reuse, `Policies`, Rate Limiting `"auth"`, `DbSeeder`, Unit tests Auth | 4 | Chưa làm |
| **Tấn Lộc** *(TV1)* | `feature/ext-user-reviews` | 2 | `[MR02]` Đánh giá uy tín người bán (1–5 sao) + Unit tests | 2 | Chưa làm |
| **Gia Hưng** *(TV2)* | `feature/offers-bidding` | 1 | Trả giá & tự từ chối các `Pending` khác khi chấp nhận (`QT02–QT05`) + Unit tests | 3 | Chưa làm |
| **Gia Hưng** *(TV2)* | `feature/qr-transactions` | 2 | `[Đặc thù QR]` Ký số HMAC-SHA256 TTL 15p & quét QR chốt đơn (`QT09–QT12`) + Unit tests | 3 | Chưa làm |
| **Gia Hưng** *(TV2)* | `feature/ext-saved-listings` | 3 | `[MR03]` Lưu tin yêu thích 4 tầng (`SavedListing`, `UNIQUE (UserId, ListingId)`) + Unit tests | 3 | Chưa làm |
| **Gia Hưng** *(TV2)* | `feature/docker-ci` | 4 | Dockerfile Alpine (`< 200 MB`), `docker-compose.yml`, GitHub Actions CI, hoàn thiện `README.md` | 2 | Chưa làm |
| **Lê Tiến** *(TV3)* | `feature/categories-listings` | 1 | CRUD Danh mục & Tin đăng, tìm kiếm/lọc/phân trang `PagedResult<T>` (`QT01, QT04, QT08`) + Unit tests | 3 | Chưa làm |
| **Lê Tiến** *(TV3)* | `feature/reports-moderation` | 2 | Báo cáo vi phạm (3 người tự ẩn `HiddenByReports`, chống trùng `409`) & Admin duyệt (`QT02, QT06–QT08`) + Unit tests | 3 | Chưa làm |
| **Lê Tiến** *(TV3)* | `feature/ext-analytics-dapper` | 3 | `[MR01]` Thống kê Dapper & xuất CSV/JSON (Strategy + Factory Pattern) + `SqliteDb.cs` & tests | 3 | Chưa làm |
| **Lê Tiến** *(TV3)* | `feature/integration-tests` | 4 | Integration Tests (`WebApplicationFactory`, `DealFlowApiTests`), SQLite `UNIQUE` tests, `demo.sh`, Coverlet `>= 50%` | 3 | Chưa làm |

**Tổng khối lượng:** **Tấn Lộc:** 12 *(đã xong 6)* | **Gia Hưng:** 11 | **Lê Tiến:** 12 — **Tổng 35 commit / 12 nhánh**.  
*Lưu ý Đợt 1:* Merge `feature/auth-security` vào `main` trước để các nhánh sau dùng chung `Policies.AdminOnly` và `DbSeeder`.

---

## 2. Quy định Git & Pull Request (Bắt buộc)

1. **Cấm push hoặc commit trực tiếp vào `main`.**
2. Luôn đồng bộ `main` mới nhất rồi tách đúng nhánh `feature/<ten-nhanh>` theo bảng trên.
3. Chia commit nhỏ (**`< 300` dòng/commit**) theo chuẩn **Conventional Commits** (`feat`, `fix`, `test`, `chore`, `ci`).
4. Hoàn thành nhánh → tạo **Pull Request (PR)** vào `main` kèm đủ 3 mục mô tả: `What` / `Why` / `How to test`.
5. **Các thành viên còn lại bắt buộc review chéo**, kiểm tra `dotnet build` và `dotnet test` đạt rồi mới bấm **Merge PR** (người tạo PR không tự merge).

```bash
git checkout main && git pull origin main
git checkout -b feature/<ten-nhanh>
git add . && git commit -m "feat(scope): short description"
git push -u origin feature/<ten-nhanh>
# Mở Pull Request vào main trên GitHub và chờ thành viên khác review & merge
```
