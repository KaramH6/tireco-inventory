# TireCo inventory

Inventory and stock management for a tyre garage: an ASP.NET Core API (`server/`) and an Expo React Native app (`mobile/`). Built from the SDD; the build plan is in [`docs/BUILD_PLAN.md`](docs/BUILD_PLAN.md) and the endpoint contract in [`docs/API.md`](docs/API.md).

The class diagram's Administrator, Storekeeper and InventoryManager classes are not C# subclasses: roles are rows in the `Role` table and the API authorizes by the role claim in the JWT.

## Requirements

.NET 9 SDK, Visual Studio 2022 (or any editor), SQL Server LocalDB, Node 24, `dotnet tool install --global dotnet-ef --version 9.*`. On the iPhone: Expo Go (SDK 58) and an Expo account (Expo Go asks you to sign in).

## Run the API

```powershell
cd server
dotnet user-secrets init --project src/TireCo.Api
dotnet user-secrets set "Seed:DemoPassword" "<choose a demo password, 8+ characters>" --project src/TireCo.Api
# optional: a fixed JWT signing key (32+ characters). Without it, Development generates a random key
# on every start, so you are signed out whenever the API restarts. Other environments require it.
dotnet user-secrets set "Jwt:Key" "<long random string>" --project src/TireCo.Api

dotnet ef database update --project src/TireCo.Infrastructure --startup-project src/TireCo.Api
dotnet run --project src/TireCo.Api --launch-profile https
```

The connection string defaults to LocalDB (`(localdb)\MSSQLLocalDB`, database `TireCo`) in `appsettings.Development.json`. On first start in Development the API creates the demo users and about 20 demo products. Scalar API explorer: `http://localhost:5080/scalar/v1`. Health check: `GET /api/health`.

**Demo accounts** (all use `Seed:DemoPassword`): `admin` (Administrator), `manager` (Inventory Manager), `storekeeper` (Storekeeper). Five wrong passwords lock an account (`LockoutLimit` setting).

## Run the app

```powershell
cd mobile
copy .env.example .env      # EXPO_PUBLIC_API_URL, default http://localhost:5080
npm install
npx expo start              # press w for the browser (http://localhost:8081)
```

**On the iPhone** the API must be reachable over HTTPS from the phone: create a dev tunnel for port 5080 that allows anonymous access (`devtunnel host -p 5080 --allow-anonymous`, or a public Visual Studio dev tunnel) and put its URL in `mobile/.env` as `EXPO_PUBLIC_API_URL`. Then scan the QR code from `npx expo start` with Expo Go (signed in to the same Expo account).

## Tests

```powershell
cd server
dotnet test
```

The API tests use a real SQL Server database: LocalDB `TireCo_Test` by default, or the connection string in the `TIRECO_TEST_CONNECTION` environment variable. The database is dropped and recreated by the tests.

```powershell
cd mobile
npx tsc --noEmit
npx expo export --platform web
```

## Layout

`server/src/TireCo.Core` entities, DTOs, service interfaces and services; `TireCo.Infrastructure` EF Core context, configurations, migrations, dev seeder; `TireCo.Api` controllers and auth setup; `mobile/src/app` Expo Router screens, `mobile/src/{api,auth,components,theme,types}` the shared client code.
