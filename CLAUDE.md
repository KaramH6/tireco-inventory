# TireCo: rules for every coding session

**Always invoke `/ponytail:ponytail` (full) before writing code**: the smallest complete change, standard patterns, no clutter. Karam must be able to explain every file in the oral exam.

Read `docs/BUILD_PLAN.md` (Parts 2, 3 and your sprint) and `docs/API.md` (the endpoint and DTO contract) first.

## Shared rules (Build Plan, Part 4.0)

- Follow the SDD: table and column names from the physical ERD, class and method names from the class diagram (C# PascalCase), screen names from the sitemap. Do not add features outside the SDD.
- Layers: controllers only map HTTP to service calls; all rules live in `TireCo.Core/Services`; only `TireCo.Infrastructure` knows EF Core configuration.
- Every endpoint has `[Authorize]` with the roles in Plan Part 2.2. Only `POST /api/auth/login` and `GET /api/health` are anonymous.
- Errors are Problem Details. Validation errors list the field.
- `async` all the way, `CancellationToken` passed through.
- Never edit or delete a stock movement. Quantity changes only via `StockMovementService`.
- No secrets in Git: connection string and JWT key in `dotnet user-secrets`, API URL in `mobile/.env` (`EXPO_PUBLIC_API_URL`), with `.env.example` committed.
- TypeScript strict mode. Styles from `src/theme`, no inline magic colours. Every touchable has an accessibility label. Status badges always show the word, not only the colour.
- Each new business rule gets at least one test.
- Comments explain why, not what. Prefer plain, conventional code over clever code.
- Commit messages: `Sprint N: <what changed>`.

## Where things go

- New service: interface in `TireCo.Core/Interfaces`, class in `TireCo.Core/Services`, one line in `AddTireCoServices()` (`TireCo.Api/Extensions`), a controller in `TireCo.Api/Controllers`. DTOs already exist in `TireCo.Core/Dtos`.
- Stack: .NET 9, EF Core 9, Expo SDK 58, Node 24. Do not upgrade.
