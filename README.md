# Next.js + .NET 8 + MSSQL + Stripe Payment Gateway

## Architecture
- **Frontend (`frontend/`)**: Next.js (App Router, TypeScript, Tailwind CSS) on `http://localhost:3000`
- **Backend (`backend/`)**: ASP.NET Core 8 Web API + Entity Framework Core (`SqlServer`) + `Stripe.net` on `http://localhost:5216`
- **Database (`docker-compose.yml`)**: Microsoft SQL Server 2022 in Docker on `localhost:1433`

## Local Development Setup

### 1. Start MSSQL Database
```bash
docker compose up -d
```

### 2. Configure & Run .NET 8 Backend
Copy the example config and add your Stripe test keys (`sk_test_...`, `whsec_...`):
```bash
cp backend/appsettings.Development.json.example backend/appsettings.Development.json
cd backend
dotnet run
```
On startup, EF Core automatically creates `PaymentGatewayDb` and seeds 3 sample products.

### 3. Forward Stripe Webhooks (New Terminal)
```bash
stripe listen --forward-to http://localhost:5216/api/webhooks/stripe
```
Copy the `whsec_...` signing secret printed by `stripe listen` into `backend/appsettings.Development.json`.

### 4. Run Next.js Frontend (New Terminal)
```bash
cd frontend
npm run dev
```
Open `http://localhost:3000`.
