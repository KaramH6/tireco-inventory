# TireCo API contract

Source: `docs/BUILD_PLAN.md`, Part 4 (Sprints 1 to 5). DTOs live in `server/src/TireCo.Core/Dtos`; the mobile app mirrors them in `mobile/src/types/api.ts`.
Roles: **A** Administrator, **M** Inventory Manager, **S** Storekeeper, **any** = signed in.
Errors are RFC 9457 Problem Details. Validation and field-level rule errors use `errors: { field: [message] }`.
Status codes: 400 rule or validation, 401 not signed in or wrong credentials, 403 role or locked/inactive account, 404, 409 conflict or stock changed.
Enums travel as strings (`StockIn`, `LowStock`, `Open`, ...). Dates are ISO 8601 UTC.
List endpoints marked "paged" return `PagedResult<T>` (`items, page, pageSize, totalCount`).

| Status | Method and route | Roles | Request | Response |
|---|---|---|---|---|
| Wave 0 | `GET /api/health` | anonymous | | `{ status }` |
| Wave 0 | `POST /api/auth/login` | anonymous | `LoginRequest` | `AuthResponse` |
| Wave 0 | `POST /api/auth/refresh` | any | | `AuthResponse` |
| Wave 0 | `GET /api/auth/me` | any | | `CurrentUser` |
| Wave 0 | `POST /api/auth/change-password` | any | `ChangePasswordRequest` | 204 |
| Sprint 1 | `GET /api/users?search=` | A | | `UserDto[]` |
| Sprint 1 | `GET /api/users/{id}` | A | | `UserDto` |
| Sprint 1 | `POST /api/users` | A | `CreateUserRequest` | `UserDto` |
| Sprint 1 | `PUT /api/users/{id}` | A | `UpdateUserRequest` | `UserDto` |
| Sprint 1 | `POST /api/users/{id}/deactivate` | A | | `UserDto` (not your own account) |
| Sprint 1 | `POST /api/users/{id}/activate` | A | | `UserDto` |
| Sprint 1 | `POST /api/users/{id}/reset-password` | A | `ResetPasswordRequest` | 204 |
| Sprint 1 | `POST /api/users/{id}/unlock` | A | | `UserDto` |
| Sprint 1 | `GET /api/roles` | A | | `RoleDto[]` |
| Sprint 1 | `GET /api/settings` | any | | `SettingsDto` |
| Sprint 1 | `PUT /api/settings` | A | `SettingsDto` | `SettingsDto` |
| Sprint 1 | `GET /api/units` | any | | `UnitDto[]` |
| Sprint 1 | `POST /api/units` | A | `UnitRequest` | `UnitDto` |
| Sprint 1 | `PUT /api/units/{id}` | A | `UnitRequest` | `UnitDto` |
| Sprint 1 | `DELETE /api/units/{id}` | A | | 204 (409 if a product uses it) |
| Sprint 2 | `GET /api/categories` | any | | `CategoryDto[]` |
| Sprint 2 | `POST /api/categories` | M | `CategoryRequest` | `CategoryDto` |
| Sprint 2 | `PUT /api/categories/{id}` | M | `CategoryRequest` | `CategoryDto` |
| Sprint 2 | `DELETE /api/categories/{id}` | M | | 204 (409 if products exist) |
| Sprint 2 | `GET /api/products?page=&pageSize=` | M, S | `ProductQuery` | paged `ProductListItem` |
| Sprint 2 | `GET /api/products/{id}` | M, S | | `ProductDetail` (last 10 movements) |
| Sprint 2 | `POST /api/products` | M | `CreateProductRequest` | `ProductDetail` |
| Sprint 2 | `PUT /api/products/{id}` | M | `UpdateProductRequest` | `ProductDetail` |
| Sprint 2 | `DELETE /api/products/{id}` | M | | 204 (409 if it has movements) |
| Sprint 2 | `POST /api/products/{id}/deactivate`, `/activate` | M | | `ProductDetail` |
| Sprint 3 | `POST /api/stock-movements/stock-in` | M, S | `StockInRequest` | `MovementResult` |
| Sprint 3 | `POST /api/stock-movements/stock-out` | M, S | `StockOutRequest` | `MovementResult` |
| Sprint 3 | `POST /api/stock-movements/adjustment` | M | `AdjustmentRequest` | `MovementResult` |
| Sprint 3 | `GET /api/stock-movements?productId=&page=` | M, S | `MovementQuery` | paged `MovementDto` |
| Sprint 3 | `GET /api/products/low-stock` | M, S | | `ProductListItem[]` |
| Sprint 3 | `GET /api/dashboard` | any | | `DashboardDto` |
| Sprint 4 | `GET /api/jobs?status=&search=` | M, S | `JobQuery` | `JobListItem[]` |
| Sprint 4 | `POST /api/jobs` | M, S | `OpenJobRequest` | `JobDetail` |
| Sprint 4 | `GET /api/jobs/{id}` | M, S | | `JobDetail` |
| Sprint 4 | `POST /api/jobs/{id}/parts` | M, S | `IssuePartRequest` | `JobDetail` (open jobs only) |
| Sprint 4 | `POST /api/jobs/{id}/close` | M, S | | `JobDetail` |
| Sprint 5 | `GET /api/products?search=&categoryId=&status=&isActive=&page=&pageSize=` | M, S | `ProductQuery` | paged `ProductListItem` |
| Sprint 5 | `GET /api/reports/current-stock?categoryId=` | A, M | `ReportFilter` | `CurrentStockRow[]` |
| Sprint 5 | `GET /api/reports/low-stock` | A, M | | `LowStockRow[]` |
| Sprint 5 | `GET /api/reports/movement-history?from=&to=&product=&type=&user=` | A, M | `ReportFilter` | `MovementHistoryRow[]` |
| Sprint 5 | `GET /api/reports/parts-used?plate=&from=&to=` | A, M | `ReportFilter` | `PartsUsedRow[]` |
| Sprint 5 | `GET /api/reports/{type}/export?...` | M | `ReportFilter` | `text/csv` |

Notes: `Quantity` on movements is signed (StockIn +, StockOut −, Adjustment ±). `AdjustmentRequest.CountedQuantity` is the counted total; the server stores the difference. `{type}` is a `ReportType`: `CurrentStock`, `LowStock`, `MovementHistory`, `PartsUsed`. The history filters `product` (name or code) and `user` (full name) match any part of the text. `from` and `to` are whole days in the server's local time, both included; times in the CSV are local too. A `status` filter returns active products only.
