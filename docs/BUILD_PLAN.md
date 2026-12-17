# TireCo Inventory Management System: Build Plan

Prepared 17/12/2026. Planning only: no app code has been written yet.

Sources read for this plan (all in `D:\Karam's Folders\uni\Y3_S1\Application`):

- `AB\AB_AppDevFA26_RQF22.pdf` (assignment brief, Topic 1 and Activities 1 to 5)
- `AB\SDD_Template_2022.docx`
- `AB\KaramHarb_SDD_TireCo_AppDevelopment.docx` (Revision 1.5, Sections 1 to 4 done, 5.1 and 5.2.1 drafted)
- `AB\Section5_1_PeerReview.txt`, `AB\Section5_2_1_Database.txt`
- `AB\KaramHarb_TireCo_Presentation.pptx`
- `AB\drawings\*.drawio` (use case, activity, component, class, logical and physical ERD, sitemap)
- Mockups and wireframes embedded in the SDD (Figures 10 to 13)
- `slides\10 Testing and Implementation Stages.pdf` (test case types the tutors expect)

Anything below marked **ASSUMPTION** is my proposal and needs Karam's OK. Anything marked **OPEN** is missing and listed in Part 7.

---

## Locked decisions (17/12/2026, these override anything below)

- **Code first.** SDD writing is paused until the app works.
- **Auth:** own `User`/`Role` tables (as the ERD) + Identity's `PasswordHasher<User>` + JWT.
- **.NET 9** (SDK 9.0.304 already installed) with **Visual Studio 2022**, EF Core 9. Wherever this plan says .NET 10 or Visual Studio 2026, read .NET 9 and Visual Studio 2022.
- **Expo SDK 58** (Expo Go on Karam's iPhone: SDK 58.0.0, client 58.0.9). Node v24.14.1. SQL Server **LocalDB** (`MSSQLLocalDB`).
- **Repo:** https://github.com/KaramH6/tireco-inventory (public).
- **Figma:** design file `9A0aTE8zrGYW0FmIa1YhEQ` (TireCo App Design, page 0:1, board frame 2:7, phone frames under it), Make file `G4fr3eegDvMonj3w9biwkr` (TireCo Design Board). Cloud threads cannot download figma.com screenshot URLs: call get_screenshot with `enableBase64Response: true`.
- **Screens:** core functionality only, not bound to the SDD's screen list.
- **Every coding session invokes `/ponytail:ponytail` (full)**: smallest complete change, standard patterns, no clutter.
- **Planning on Opus, implementing on Sonnet**, in parallel waves (Part 4).

---

## Part 1. What the brief still asks for

| Brief item | What it needs | SDD section | Status |
|---|---|---|---|
| Activity 4.1 | Peer review documented | 5.1.1 | Drafted |
| Activity 4.2 | Feedback interpreted, SDD changed, new opportunities | 5.1.2 | Drafted, but Section 2.3.1 is not updated yet (see Part 6) |
| Activity 4.3 | **Fully functional application** built from the SDD, with screenshots in the SDD as evidence of the tools, techniques and methodology | 5.2 (5.2.1 Database, 5.2.2 Screenshots) | 5.2.1 drafted. App not started |
| Activity 4.4 | Justify improvements from peer feedback, included or not, and why | 5.3 | Not started |
| Activity 5.1 | Performance review against problem statement and requirements, measured against the original prediction | 6.2 | Not started |
| Activity 5.2 | Critical review of design, development and testing (strengths, weaknesses, recommendations), then each risk's likelihood and mitigation | 6.3 | Not started |
| Activity 5.3 | Opportunities for further development | 6.4 | Not started |
| Template 6.1 | Test plan: **every** functional requirement has a test case, plus **five** non-functional test cases (UI, performance, integration, usability, database). Columns: Test ID, Module, Assumption/Precondition, Test data, Expected, Actual (Priority is also listed in the template notes) | 6.1 | Not started |
| Template 7 | Implementation plan (user notification, training, installation, integration into daily work) and support plan | 7 | Not started |
| Submission | SDD as .docx (not PDF, not zipped). Working application uploaded to eLearning. Oral exam after 14/01/2027 | | |

Client-wide rules from the brief that the app must show: data in a database; add, view, update and delete; multiple users with different roles; an admin who manages settings and users; authentication and role-based access. All five are covered below.

**Deadline maths.** Submission is 14/01/2027, four weeks from today. The SDD promises six one-week Sprints, which would end around 28/01. The plan below keeps the same six Sprints and the same order but makes each one about 3 to 4 days. That difference is worth writing up honestly in 6.3 (critical review of development).

---

## Part 2. Architecture (as designed in the SDD)

```
iPhone (Expo Go)  ─┐
                   ├── HTTPS + JWT ──>  TireCo.Api (ASP.NET Core Web API, .NET 10)
Browser (Expo web)─┘                       Controllers  ->  Services  ->  TireCoDbContext (EF Core)  ->  SQL Server
```

This follows the component diagram exactly: one React Native client with role-specific screens, `ITireCoApi` as the only door into the server, controllers calling six services (Authentication, User and Settings, Product Catalogue, Stock Movement, Vehicle Job, Reporting), and one data access component behind `IDataAccess`.

### 2.1 Key technical decisions

1. **Authentication (DECIDED 17/12/2026: own tables + JWT).** The SDD's text says ASP.NET Core Identity manages users, roles and lockout. The ERD and class diagram instead define our own `User` and `Role` tables with `PasswordHash`, `FailedLoginCount`, `IsLocked`, and a lockout limit that the admin changes at run time in `AppSetting`. Full Identity would create its own `AspNetUsers`, `AspNetRoles` and `AspNetUserRoles` tables (many roles per user) and reads lockout settings from code, so the database would no longer match the ERD.
   **Decision:** keep the ERD tables exactly as designed, hash passwords with Identity's `PasswordHasher<User>` (PBKDF2, from `Microsoft.Extensions.Identity.Core`), and issue JWT bearer tokens with a `role` claim. Lockout and session timeout read from `AppSetting`. The SDD sentence in 4.2.1 then needs a one-line change ("uses ASP.NET Core Identity's password hasher" instead of "ASP.NET Core Identity manages users, passwords and roles").
2. **Session timeout (FR-02, NFR-SEC-02).** The access token lives for `SessionTimeoutMinutes` (default 20). The client calls `POST /api/auth/refresh` whenever it makes a request and the token is past half its life, so an active user stays in and an idle user is logged out by the server's own expiry. The client also runs an inactivity timer that logs out locally. Refresh re-checks that the user is still active and not locked, so a deactivated user is out within one timeout. Logout is client-side (the token is discarded). Be ready to explain in the oral that a JWT cannot be revoked early, which is why its lifetime is short.
3. **Quantity changes (SR-04, SR-05, NFR-REL-01, NFR-REL-02, RV-03).** Only `StockMovementService` changes `Product.QuantityOnHand`, through `Product.ApplyMovement()` as in the class diagram. The movement row and the new quantity are saved in one `SaveChanges` (one transaction). `QuantityOnHand` is configured in EF Core as a **concurrency token**, so if two storekeepers take the last unit at the same moment, the second save fails with a concurrency error and the API returns `409 Conflict` ("stock changed, please try again"). No schema change is needed. The CHECK constraint `QuantityOnHand >= 0` is the last line of defence.
4. **Quantity sign convention (ASSUMPTION).** `StockMovement.Quantity` is signed: StockIn is positive, StockOut (including parts issued to a job) is negative, Adjustment is the counted quantity minus the quantity on hand (either sign, never 0, matching `CHECK <> 0`). Then `SUM(Quantity)` per product always equals `QuantityOnHand`, which makes NFR-REL-02 a one-line database test.
5. **Opening quantity (FR-M-01).** Adding a product with an opening quantity above zero also saves a StockIn movement with reason "Opening stock", so even the first quantity has a movement behind it. A product with any movement can only be deactivated, not deleted (FR-M-03).
6. **Stock status (SR-06).** Never stored. Out of Stock when quantity is 0, Low Stock when quantity is below the minimum, otherwise In Stock. Worked out in `Product.GetStockStatus()` and, for filtering, by the same rule in the LINQ query.
7. **Reorder suggestion (peer feedback 1).** Low stock report column: `(MinimumStockLevel × 2) − QuantityOnHand`, calculated when the report runs.
8. **Movements are append-only (SR-07).** There is no update or delete endpoint for movements.
9. **Confirmation before saving (NFR-USA-03).** Stock out, issuing a part and closing a job show a confirmation dialog in the app before the request is sent.
10. **Errors.** The API returns RFC 9457 Problem Details (built into ASP.NET Core) for every error, with field errors for validation. The app shows them under the matching field or as a banner.
11. **Validation (SR-08, NFR-SEC-03).** Request DTOs use data annotations, services enforce the business rules, the database enforces unique and CHECK constraints. EF Core parameterises every query. The app also validates forms, but only for usability: the server is the authority.
12. **HTTPS for the iPhone demo (NFR-SEC-04).** An iPhone will not trust the laptop's development certificate. Use a Visual Studio **dev tunnel** (or `devtunnel` CLI), which gives the API a public HTTPS address with a trusted certificate. The browser on the laptop can use `https://localhost` directly.
13. **Token storage.** `expo-secure-store` on the iPhone (iOS Keychain). On the web, `sessionStorage` (closed with the tab), because SecureStore does not exist in the browser.
14. **Export (FR-M-11, ASSUMPTION).** CSV, produced by the API. On the web the file downloads; on the iPhone it opens the share sheet (`expo-file-system` + `expo-sharing`).

### 2.2 Role permissions (from the sitemap and use case diagram)

A = Administrator, M = Inventory Manager, S = Storekeeper. The server enforces every row with `[Authorize(Roles = ...)]`; the app only hides what the role cannot use.

| Area | A | M | S |
|---|---|---|---|
| Log in, log out, change own password, dashboard | ✓ | ✓ | ✓ |
| Users (list, add, edit, activate/deactivate, reset password, unlock) | ✓ | | |
| Application settings and units of measure | ✓ | | |
| Products and product details (view, search, filter) | | ✓ | ✓ |
| Add, edit, delete or deactivate product; set minimum level | | ✓ | |
| Categories | | ✓ | |
| Stock in, stock out | | ✓ | ✓ |
| Stock adjustment | | ✓ | |
| Vehicle jobs (list, open, issue parts, close, view cost) | | ✓ | ✓ |
| Low-stock alerts list | | ✓ | ✓ |
| Reports (view) | ✓ (read only) | ✓ | |
| Export report | | ✓ (ASSUMPTION: the use case diagram extends Export only from Generate Reports) | |

### 2.3 Database

Exactly the eight tables of the updated physical ERD (Figure 8, updated version in 5.1.2): `Role`, `User`, `Category`, `Unit`, `Product`, `StockMovement`, `VehicleJob`, `AppSetting`, with the column types, UNIQUE, DEFAULT and CHECK constraints listed there, including `StockMovement.SupplierName NVARCHAR(100) NULL`. Built with EF Core Fluent API configurations (one `IEntityTypeConfiguration<T>` per table) and migrations. Foreign keys use `ON DELETE NO ACTION` (restrict), so nothing with history can be removed by a cascade.

Seed data (via EF Core `HasData` for fixed rows, and a development-only seeder for demo rows):

- Roles: Administrator, Inventory Manager, Storekeeper
- One admin account (username and first password from user secrets, never committed)
- Units: Piece, Set, Litre, Bottle (match the mockups; final list OPEN)
- AppSetting keys (ASSUMPTION, names to confirm): `GarageName`, `GaragePhone`, `GarageAddress`, `Currency` (`JOD`), `DefaultMinimumStockLevel`, `PasswordMinLength` (8), `LockoutLimit` (5), `SessionTimeoutMinutes` (20)
- Demo data with made-up names only (slide 9: no real personal data in prototypes): categories, about 30 products, a few jobs and movements
- A separate performance seed of 5,000 products and a year of movements, for NFR-PER-01 and NFR-PER-02 tests (RT-04)

Job numbers: `JOB-YYYY-NNNN`, generated by the server, as in mockup 05 (`JOB-2026-0142`). ASSUMPTION.

---

## Part 3. Proposed repository structure

One GitHub repository (private), e.g. `tireco-inventory` (name OPEN).

```
tireco-inventory/
├─ README.md                    how to run the API and the app, demo accounts
├─ CLAUDE.md                    shared rules for every coding session (Part 4.0, copied in)
├─ .gitignore                   Visual Studio + Node + Expo
├─ .editorconfig
├─ docs/
│  └─ BUILD_PLAN.md             this file
├─ server/
│  ├─ TireCo.slnx
│  ├─ src/
│  │  ├─ TireCo.Api/            presentation layer
│  │  │  ├─ Controllers/        AuthController, UsersController, SettingsController, UnitsController,
│  │  │  │                      CategoriesController, ProductsController, StockMovementsController,
│  │  │  │                      JobsController, ReportsController, DashboardController
│  │  │  ├─ Auth/               JWT setup, Roles constants, current-user accessor
│  │  │  ├─ Program.cs          DI, auth, CORS, Problem Details, OpenAPI
│  │  │  └─ appsettings*.json   no secrets in here
│  │  ├─ TireCo.Core/           business logic layer
│  │  │  ├─ Entities/           User, Role, Product, Category, Unit, StockMovement, VehicleJob, AppSetting
│  │  │  ├─ Enums/              MovementType, StockStatus, JobStatus, ReportType
│  │  │  ├─ Dtos/               request and response records per area
│  │  │  ├─ Services/           AuthService, UserService, SettingsService, ProductService,
│  │  │  │                      StockMovementService, VehicleJobService, ReportService
│  │  │  ├─ Interfaces/         IDataAccess and one interface per service
│  │  │  └─ Exceptions/         NotFound, Conflict, BusinessRule exceptions (mapped to Problem Details)
│  │  └─ TireCo.Infrastructure/ data access layer
│  │     ├─ Data/TireCoDbContext.cs  (implements IDataAccess)
│  │     ├─ Data/Configurations/     one Fluent API class per table
│  │     ├─ Data/Seed/
│  │     └─ Migrations/
│  └─ tests/
│     └─ TireCo.Tests/          xUnit: service rules + API integration tests (WebApplicationFactory, LocalDB test database)
└─ mobile/                       Expo app (TypeScript, Expo Router)
   ├─ app/
   │  ├─ _layout.tsx            AuthProvider, redirects to login when signed out
   │  ├─ login.tsx              mockup 01
   │  └─ (app)/
   │     ├─ _layout.tsx         bottom tabs, built from the user's role
   │     ├─ index.tsx           Home dashboard, mockup 02
   │     ├─ products/           index (mockup 03), [id] details, new, [id]/edit, categories
   │     ├─ stock/              index: Stock In / Stock Out / Adjustment tabs, mockup 04
   │     ├─ jobs/               index, new, [id] (mockup 05), [id]/issue
   │     ├─ low-stock.tsx
   │     ├─ reports/            index, mockup 06
   │     ├─ users/              index (mockup 07), new, [id]
   │     ├─ settings/           application settings + units
   │     └─ account/            my account, change password, log out
   └─ src/
      ├─ api/                   client.ts (fetch wrapper, token, refresh, Problem Details), one file per area
      ├─ auth/                  AuthContext, tokenStorage (SecureStore / sessionStorage), inactivity timer
      ├─ components/            Card, StatCard, StatusBadge, ListRow, SearchBar, FilterChips, QuantityStepper,
      │                         SegmentedTabs, PrimaryButton, OutlineButton, FormField, ConfirmDialog, EmptyState
      ├─ theme/                 colours, spacing, type scale (from Figma)
      └─ types/                 TypeScript types matching the API DTOs
```

Three server projects make the three layers of NFR-MAI-01 visible in the solution, which is easy to show in the oral and in screenshots. No extra repository layer on top of EF Core: the `DbContext` already is the unit of work, and `IDataAccess` is the interface the component diagram names.

Libraries (all standard, nothing exotic): server: EF Core SQL Server, `Microsoft.AspNetCore.Authentication.JwtBearer`, `Microsoft.Extensions.Identity.Core` (password hasher only), `Microsoft.AspNetCore.OpenApi` plus Scalar for an API test page, xUnit, `Microsoft.AspNetCore.Mvc.Testing`. App: Expo Router, `expo-secure-store`, `expo-file-system`, `expo-sharing`, `@expo/vector-icons`. No state-management or form library: React state, a small typed API client and custom hooks are enough here and easier to defend in the oral.

---

## Part 4. Phases

Each phase is one Sprint from SDD 4.2 (plus a Sprint 0 for setup) and is written so a fresh Sonnet thread can pick it up. A phase thread should: read `CLAUDE.md` and this file's Part 2, Part 3 and its own phase; work on a branch `sprint-N-<name>`; open a pull request; finish with the "Done when" list green and the screenshots listed.

### 4.0 Shared rules for every phase (goes into CLAUDE.md)

- Follow the SDD: table and column names from the physical ERD, class and method names from the class diagram (C# PascalCase), screen names from the sitemap. Do not add features outside the SDD.
- Layers: controllers only map HTTP to service calls; all rules live in `TireCo.Core/Services`; only `TireCo.Infrastructure` knows EF Core configuration.
- Every endpoint has `[Authorize]` with the roles in Part 2.2. Only `POST /api/auth/login` is anonymous.
- Errors are Problem Details. Validation errors list the field.
- `async` all the way, `CancellationToken` passed through.
- Never edit or delete a stock movement. Quantity changes only via `StockMovementService`.
- No secrets in Git: connection string and JWT key in `dotnet user-secrets`, API URL in `mobile/.env` (`EXPO_PUBLIC_API_URL`), with `.env.example` committed.
- TypeScript strict mode. Styles from `src/theme`, no inline magic colours. Every touchable has an accessibility label. Status badges always show the word, not only the colour.
- Each new business rule gets at least one test.
- Comments explain why, not what. Karam must be able to explain every file in the oral, so prefer plain, conventional code over clever code.
- Commit messages: `Sprint N: <what changed>`.

### Sprint 0. Repository, scaffolding and database (17–19/12)

**Goal:** both projects run, the database exists with all eight tables, and the app can call the API.

Server:
- Create the solution and three projects plus the test project as in Part 3, targeting .NET 10 (LTS).
- Entities and enums exactly as the class diagram and physical ERD (including `SupplierName`).
- `TireCoDbContext` with one configuration class per table: lengths, UNIQUE indexes, DEFAULTs, CHECK constraints (`HasCheckConstraint`), restrict deletes, `QuantityOnHand` as concurrency token.
- Initial migration; seed Roles, Units, AppSettings; development seeder for the admin account and demo data.
- `GET /api/health` (anonymous) for connection checks; OpenAPI + Scalar page in Development.
- CORS policy allowing only the Expo web origin (`http://localhost:8081`) and the dev tunnel host.

Mobile:
- `npx create-expo-app` with TypeScript and Expo Router, on the SDK that the App Store Expo Go on Karam's iPhone supports (check before scaffolding, see Part 7).
- `src/theme` from the Figma file; base components (Card, PrimaryButton, FormField, StatusBadge) styled to match the mockups.
- `src/api/client.ts` reading `EXPO_PUBLIC_API_URL`; a temporary screen that calls `/api/health`.

Done when: `dotnet ef database update` creates the eight tables matching the ERD; the health check answers from the browser and from the iPhone over the dev tunnel; README explains how to run both.
Screenshots for SDD 5.2.2: Solution Explorer showing the three layers; the eight tables in SQL Server Object Explorer or SSMS; the migrations folder; the GitHub repository.
Oral prep: why three projects; what a migration is; what CORS is and why it is limited.

### Sprint 1. Login, roles, users and settings (19–22/12)

Requirements: FR-01 to FR-04, FR-A-01 to FR-A-06, SR-02, SR-03, SR-08, NFR-SEC-01, NFR-SEC-02, NFR-MAI-02.

Endpoints:

| Method and path | Roles | Purpose |
|---|---|---|
| `POST /api/auth/login` | anonymous | Check active and not locked first, then the password. Wrong password increments `FailedLoginCount`; at `LockoutLimit` set `IsLocked`. Always the same "incorrect username or password" message. Success resets the counter and returns token, expiry, user and role |
| `POST /api/auth/refresh` | any | New token if the user is still active and not locked |
| `GET /api/auth/me` | any | Current user and role |
| `POST /api/auth/change-password` | any | Current + new password, `PasswordMinLength` enforced |
| `GET /api/users?search=` | A | List and search (FR-A-06) |
| `GET /api/users/{id}` | A | Details |
| `POST /api/users` | A | Create with full name, username, role and a first password |
| `PUT /api/users/{id}` | A | Edit name and role |
| `POST /api/users/{id}/deactivate`, `/activate` | A | FR-A-03. An admin cannot deactivate their own account |
| `POST /api/users/{id}/reset-password` | A | Admin sets a temporary password (ASSUMPTION) |
| `POST /api/users/{id}/unlock` | A | Clears `IsLocked` and the counter |
| `GET /api/roles` | A | For the role picker |
| `GET /api/settings` | any | Settings the app needs (currency, password length, timeout, default minimum) |
| `PUT /api/settings` | A | Update; sets `UpdatedByUserId` |
| `GET /api/units` | any | Units for pickers |
| `POST`, `PUT`, `DELETE /api/units/{id}` | A | Units are managed inside Settings. Delete only if no product uses it |

Screens: Login (mockup 01, including the locked message), role-based bottom tabs, Users list (mockup 07: role chip, Active / Locked / Inactive badge, Unlock link), Add/Edit User, Application Settings with a Units section, My Account with Change Password and Log out, inactivity logout.
Tests: lockout after the limit; a locked user with the right password is refused; a Storekeeper calling `/api/users` gets 403; password hash is not the password; short password refused.
Done when: each of the three seeded roles logs in and sees only its tabs; admin can do every user action; locking works end to end.
Screenshots: login, locked message, users list, settings, a 403 in Scalar for a Storekeeper token.
Oral prep: hashing vs encryption; what is inside a JWT; why the role is checked on the server; why the error message does not say which field was wrong.

### Sprint 2. Products and categories (22–25/12)

Requirements: FR-M-01 to FR-M-05, FR-S-09, SR-08.

| Method and path | Roles | Purpose |
|---|---|---|
| `GET /api/categories` | M, S | List |
| `POST`, `PUT`, `DELETE /api/categories/{id}` | M | Delete only if no products (409 otherwise) |
| `GET /api/products?page=&pageSize=` | M, S | Paged list (search and filters are added in Sprint 5) |
| `GET /api/products/{id}` | M, S | Details: quantity, minimum, status, unit, category, last 10 movements |
| `POST /api/products` | M | Unique code; opening quantity creates an "Opening stock" movement; minimum defaults to `DefaultMinimumStockLevel` |
| `PUT /api/products/{id}` | M | Edit details and minimum level. Quantity is not accepted here |
| `DELETE /api/products/{id}` | M | Only if the product has no movements; otherwise 409 suggesting deactivation |
| `POST /api/products/{id}/deactivate`, `/activate` | M | FR-M-03 |

Screens: Product List (mockup 03 layout, without search/filter yet), Product Details, Add/Edit Product (category and unit pickers), Categories.
Tests: duplicate code refused; opening quantity creates a movement and the sum equals quantity on hand; delete with movements refused; status calculation for 0, below minimum and above.
Done when: the manager can manage products and categories; the storekeeper sees products read-only.
Screenshots: product list, add product form with a validation error, product details.

### Sprint 3. Stock in, stock out, adjustments and low stock (25–28/12)

Requirements: FR-S-01, FR-S-02, FR-S-10, FR-M-06, FR-05 (counts), SR-04 to SR-07, NFR-REL-01, NFR-REL-02, NFR-USA-01, NFR-USA-03.

| Method and path | Roles | Purpose |
|---|---|---|
| `POST /api/stock-movements/stock-in` | M, S | Product, quantity > 0, date, supplier name, delivery note number |
| `POST /api/stock-movements/stock-out` | M, S | Product, quantity > 0, reason (damage, return, other). Refused if more than on hand |
| `POST /api/stock-movements/adjustment` | M | Product, counted quantity, reason. Saves the difference; refused if the difference is 0 |
| `GET /api/stock-movements?productId=&page=` | M, S | Movement list for a product |
| `GET /api/products/low-stock` | M, S | Low and out-of-stock products |
| `GET /api/dashboard` | any | Total products, low stock, out of stock, open jobs (0 until Sprint 4) and the first few low-stock items |

Every save records the user from the token and the product's current price in `UnitPrice`. Concurrency conflict returns 409.
Screens: Record Stock Movement (mockup 04: segmented tabs, product picker, quantity stepper, "new quantity after saving" banner, supplier name and delivery note on Stock In, reason on Out and Adjustment; Adjustment tab only for M; confirm dialog on Stock Out), Low-Stock Alerts list, Home dashboard (mockup 02, with quick actions per role).
Tests: stock-out above quantity refused and nothing saved; two parallel stock-outs of the last unit, exactly one succeeds; sum of movements equals quantity on hand after a mixed sequence; adjustment of 0 refused; there is no update or delete route for movements.
Done when: a storekeeper can record a movement in under a minute (time it for NFR-USA-01); the dashboard counts change straight after a movement.
Screenshots: each tab of the stock form, the confirm dialog, the dashboard, the low-stock list.
Oral prep: what a transaction is; what optimistic concurrency is and why it stops negative stock.

### Sprint 4. Vehicle jobs and parts issued (28–31/12), the sixth feature

Requirements: FR-S-03 to FR-S-06.

| Method and path | Roles | Purpose |
|---|---|---|
| `GET /api/jobs?status=&search=` | M, S | Search by job number or plate |
| `POST /api/jobs` | M, S | Plate, make, model. Server generates `JobNumber`, sets `DateOpened`, `Status = Open`, `OpenedByUserId` |
| `GET /api/jobs/{id}` | M, S | Job, parts issued (product, quantity, unit price, line total) and total parts cost |
| `POST /api/jobs/{id}/parts` | M, S | Issue a part: a StockOut movement with `JobId`, same stock rules as Sprint 3. Only for Open jobs |
| `POST /api/jobs/{id}/close` | M, S | Sets `Closed` and `DateClosed`. No parts after closing |

Screens: Job List, Open New Job, Job Details (mockup 05: plate, make, model, opened date and by, parts issued with JOD totals, Issue Part and Close Job buttons), Issue Part (product search + quantity stepper). Confirm dialogs for Issue Part and Close Job.
Tests: issuing to a closed job refused; issuing more than on hand refused; job total uses the price at the time of issue (change the product price afterwards and the total stays the same); job numbers are unique.
Screenshots: job list, job details with parts and total, issue part, closing confirmation.

### Sprint 5. Search, filters, reports and export (31/12–03/01)

Requirements: FR-S-07, FR-S-08, FR-M-07 to FR-M-11, FR-A-07, NFR-PER-01, NFR-PER-02.

| Method and path | Roles | Purpose |
|---|---|---|
| `GET /api/products?search=&categoryId=&status=&page=&pageSize=` | M, S | Search by name or code; filter by category and status (All, In Stock, Low Stock, Out of Stock) |
| `GET /api/reports/current-stock?categoryId=` | A, M | Code, name, category, unit, quantity, minimum, status, unit price, stock value |
| `GET /api/reports/low-stock` | A, M | Low and out-of-stock items with suggested reorder quantity |
| `GET /api/reports/movement-history?from=&to=&productId=&type=&userId=` | A, M | Movement history with filters |
| `GET /api/reports/parts-used?plate=&from=&to=` | A, M | Per job: job number, plate, number of parts, total cost (mockup 06) |
| `GET /api/reports/{type}/export?...` | M | Same filters, returns `text/csv` |

Screens: search bar, status chips and category dropdown on Product List (mockup 03); Reports (mockup 06: report type tiles, from/to dates, Generate, results preview, Export).
Database: indexes on `Product.Name`, `StockMovement.MovementDate`, `StockMovement.ProductId`, `StockMovement.JobId` (a migration of its own).
Tests: each filter; reorder formula; admin can view but gets 403 on export; performance seed, search under 2 s and a year's report under 5 s (record the measured times for 6.1 and 6.2).
Screenshots: search and filter in action, each report, an exported CSV opened in Excel.

### Sprint 6. Testing, fixes and deployment (03/01–07/01)

- Write the 6.1 test table: one or more test cases per FR (FR-01 to FR-S-10, about 38), plus five non-functional ones: UI (screens on iPhone and browser), performance (NFR-PER-01/02 with the 5,000-product seed), integration (app ↔ API login flow), usability (NFR-USA-01 timed task), database (CHECK constraint refuses a negative quantity written directly with SQL). IDs like `TC-AUTH-01`, `TC-PRD-03`, `TC-NF-PER-01`.
- Run them and fill in the Actual column. Fix what fails. Re-run the automated tests after every fix (RT-05).
- Accessibility pass: labels, contrast of the status badges, text size.
- Final demo setup: database seeded with clean demo data, three demo accounts, dev tunnel, Expo Go login done.
- Upload the source to eLearning in the form the brief requires (check with the tutor whether a repository link is enough; the "no compressed file" rule is written for the SDD).

### After the build (07/01–13/01): SDD writing

5.2.2 screenshots, 5.3 potential improvements, 6.1 to 6.4, 7. These go into .txt files for Word as before. Keep the revision history up to date (1.6 for peer review changes, 1.7 for development, and so on).

---

## Part 5. Requirement traceability

| Requirement | Sprint | Endpoint(s) | Screen(s) | Table(s) |
|---|---|---|---|---|
| FR-01 log in, lockout | 1 | `POST /auth/login` | Login | User, Role, AppSetting |
| FR-02 log out, inactivity timeout | 1 | `POST /auth/refresh` | All (timer), My Account | AppSetting |
| FR-03 change password | 1 | `POST /auth/change-password` | Change Password | User |
| FR-04 role-limited functions | 1 | all (`[Authorize]`) | Tabs per role | Role |
| FR-05 dashboard counts | 3 | `GET /dashboard` | Home | Product, VehicleJob |
| FR-A-01 to A-04 user management | 1 | `/users/*` | Users, Add/Edit User | User, Role |
| FR-A-05 settings and units | 1 | `/settings`, `/units` | Application Settings | AppSetting, Unit |
| FR-A-06 search users | 1 | `GET /users?search=` | Users | User |
| FR-A-07 view reports | 5 | `GET /reports/*` | Reports | all stock tables |
| FR-M-01 to M-03 products | 2 | `/products/*` | Product List, Details, Add/Edit | Product, StockMovement |
| FR-M-04 categories | 2 | `/categories/*` | Categories | Category |
| FR-M-05 minimum level | 2 | `PUT /products/{id}` | Edit Product | Product |
| FR-M-06 adjustment | 3 | `POST /stock-movements/adjustment` | Stock form, Adjustment tab | StockMovement, Product |
| FR-M-07 to M-10 reports | 5 | `GET /reports/*` | Reports | Product, StockMovement, VehicleJob |
| FR-M-11 export | 5 | `GET /reports/{type}/export` | Reports | |
| FR-S-01, S-02 stock in/out | 3 | `/stock-movements/stock-in`, `/stock-out` | Stock form | StockMovement, Product |
| FR-S-03 to S-06 jobs | 4 | `/jobs/*` | Job List, Open Job, Job Details, Issue Part | VehicleJob, StockMovement |
| FR-S-07, S-08 search and filter | 5 | `GET /products?search&categoryId&status` | Product List | Product, Category |
| FR-S-09 product details | 2 | `GET /products/{id}` | Product Details | Product, StockMovement |
| FR-S-10 low-stock list | 3 | `GET /products/low-stock` | Low-Stock Alerts | Product |
| SR-01 to SR-08 | 0 to 3 | | | all |
| NFR-REL-01/02, RV-03 | 3 | | | Product, StockMovement |
| NFR-SEC-01 to 04 | 1, 0 | | | User, AppSetting |
| NFR-MAI-01 to 03 | 0 | | | |
| NFR-POR-01/02 | all | | iPhone + browser | |
| NFR-USA-01 to 03 | 3, 4 | | Stock form, confirm dialogs | |
| NFR-PER-01/02 | 5 | | | indexes |
| NFR-REL-03, NFR-AV-01/02 (backups, availability) | 6 / SDD 7 | | | Described in the implementation and support plan, plus one tested backup and restore |

---

## Part 6. Things in the SDD that disagree with the plan or with each other

These are not app work, but the examiner will compare the app with the SDD, so they should be fixed in Word.

1. **APK vs iPhone.** 4.2 (tools table and justification), 4.3 and risk RV-05 say the app is installed as an Android APK on the store phones. The demo is on an iPhone through Expo Go and in a browser. Either describe Expo Go and the browser as how this version is delivered and tested, with an APK or iOS build as the rollout step in Section 7, or reword 4.2. Your call.
2. **2.3.1 not updated for peer review.** FR-S-01 and FR-M-08 still have the old wording, and NFR-USA-03 is not in the Usability list, although 5.1.2 says the SDD was updated.
3. **Identity wording.** 4.2.1 says ASP.NET Core Identity manages users, passwords, roles and lockout. Decided: own User and Role tables, Identity's password hasher and JWT, so change that sentence to match.
4. **Visual Studio 2022.** 4.1.1, 4.2 and 4.2.1 name Visual Studio 2022. .NET 10 is supported in Visual Studio 2026, not 2022. .NET 8, which your lab project uses, went out of support on 10/11/2026. Recommend updating the SDD to Visual Studio 2026 and .NET 10.
5. **Caption under Revision History** reads "Table 1 Test cases plan table". Looks like a leftover caption.
6. **Revision history** stops at 1.5 (27/11). The peer review changes need a 1.6 row.
7. **Sprint length.** 4.2 says one-week Sprints; the real ones will be about half a week. Write it up in 6.3.

---

## Part 7. What I still need from Karam

Decisions:
1. ~~Auth approach~~ Decided: own User/Role tables + Identity's password hasher + JWT.
2. **Export format:** CSV (recommended) or PDF.
3. **APK wording** in the SDD (Part 6, item 1).

Design material:
4. **Figma.** Connect the Figma connector and send the file link (and which pages or frames hold the screens). Figma gives exact colours, fonts, spacing, icons and component sizes. Its generated code is web React, not React Native, so screens are rebuilt with React Native components to match the frames; they will look the same, but the code is not pasted from Figma.
5. **Screens not in the mockups:** Add/Edit Product, Categories, Product Details, Job List, Open New Job, Issue Part, Low-Stock Alerts, Add/Edit User, Application Settings, My Account / Change Password. Are any of them in Figma? If not, they will be built in the same style from the existing components (as the SDD's wireframe text says).
6. **Storekeeper's bottom tabs** (mockups show the Manager's and the Admin's only), and how the Manager reaches My Account (the avatar on the dashboard?).
7. **Logo** as SVG or PNG.
8. **Garage details** to store in settings: which fields (name, phone, address, anything else).
9. **Units list** and **categories** for the demo data (mockups show Piece, Set, Bottle and Tyres, Brakes, Fluids, Filters, Electrical, Accessories). OK to generate the rest of the demo products?
10. **Job number format** `JOB-YYYY-NNNN`: OK?

Setup facts (paste the output of these in a terminal on the laptop, or let a Remote Control session check):
11. `node -v`, `npm -v`, `git --version`, `dotnet --list-sdks`
12. Which Visual Studio version is installed, and is SQL Server Express or LocalDB installed (`sqllocaldb info`)?
13. In Expo Go on the iPhone: which SDK it supports (shown in Expo Go's settings / when opening a project), and do you have an Expo account?
14. **GitHub:** repository name, and should I create it as a private repo under KaramH6, or will you? Connect GitHub for this project at https://claude.ai/connect-github if it is not connected.
15. Is the source submitted to eLearning as a repository link, a folder of files, or a zip? (Check with the tutor.)

---

## Part 8. Tooling and how the coding will run

### Editors
- **VS Code** for the Expo app (`mobile/`). Extensions: ESLint, Prettier, Expo Tools.
- **Visual Studio 2026 Community** for the API (`server/`): best for C#, EF Core migrations, debugging, SQL Server Object Explorer, and it creates dev tunnels for the iPhone. VS Code with C# Dev Kit also works if you prefer one editor.

### Local setup (Windows)
1. **Git** and a GitHub account; clone the repo into e.g. `D:\Karam's Folders\uni\Y3_S1\Application\tireco-inventory`.
2. **Node.js 22 LTS or newer LTS** (whatever the chosen Expo SDK requires).
3. **.NET 10 SDK** (comes with Visual Studio 2026's ASP.NET workload). `dotnet tool install --global dotnet-ef`.
4. **SQL Server Express** (the SDD names Express) or **LocalDB** (installed with Visual Studio's data workload; same engine, simpler for development). SSMS optional, for screenshots of the tables.
5. **Expo:** nothing global needed (`npx expo`). On the iPhone: Expo Go from the App Store, and sign in with the same Expo account in Expo Go and in the terminal (`npx expo login`): Expo Go now requires this on iOS. Expo Go on a real iPhone only runs the **latest** SDK, so the project must be created on that SDK and not upgraded past what the App Store build supports before the oral.
6. **Dev tunnel** for HTTPS to the iPhone (Visual Studio: Tools → Options → Dev Tunnels, or the `devtunnel` CLI).

### Where Claude writes the code (three options)

| Option | How it works | Good for | Limits |
|---|---|---|---|
| A. Threads in this project | Coding threads here work in a cloud container and push to the GitHub repo; you pull and run on the laptop | Writing code while you are away | The container cannot run your SQL Server or reach your iPhone, so integration testing happens on your laptop |
| B. Remote Control from a thread | A thread here starts Claude Code on your laptop (desktop app, Settings → Claude Code → Remote Control) and works in the repo folder | Running builds, migrations, tests and the API against your real database, from here | Laptop must be on with the Claude desktop app open |
| C. Claude Code in VS Code | Install the Claude Code extension in VS Code and sign in with your Claude account; you choose the model (Sonnet for building) and approve each change | Seeing and understanding every change as it happens, which is what the oral needs | You drive it yourself, one session at a time |

**Recommendation:** C for the building (you see every diff and can ask "why" on the spot), with B as the fallback when you want a thread here to run things on your laptop. Plan in Opus here, implement on Sonnet: open each Sprint in Claude Code with "Read CLAUDE.md and docs/BUILD_PLAN.md, implement Sprint N". Nothing else needs installing for option A or B beyond the desktop app you already use.

### Version facts checked today
- Expo SDK 58 is the newest stable SDK listed by Expo; Expo Go on iOS requires login since SDK 57. ([Expo SDK 58](https://expo.dev/sdk/58), [Expo Go login](https://expo.dev/changelog/expo-go-57-login), [Expo Go version mismatch](https://docs.expo.dev/troubleshooting/expo-go-version-mismatch/))
- .NET 11 was released on 10/11/2026 (standard-term support); .NET 10 is the current LTS. ([.NET support policy](https://dotnet.microsoft.com/en-US/platform/support/policy), [.NET 11 overview](https://learn.microsoft.com/en-us/dotnet/core/whats-new/dotnet-11/overview))
- .NET 10 and 11 SDKs are listed for Visual Studio 2026 only, not 2022. ([.NET SDKs for Visual Studio](https://dotnet.microsoft.com/en-us/download/visual-studio-sdks))
- Claude Code for VS Code: [docs](https://code.claude.com/docs/en/vs-code), [Marketplace](https://marketplace.visualstudio.com/items/anthropic.claude-code)
