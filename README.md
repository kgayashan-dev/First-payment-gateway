# Next.js + .NET 8 + MSSQL + PayHere Sandbox

## Architecture
- **Frontend (`frontend/`)**: Next.js (App Router, TypeScript, Tailwind CSS) on `http://localhost:3000`
- **Backend (`backend/`)**: ASP.NET Core 8 Web API + Entity Framework Core (`SqlServer`) on `http://localhost:5216`
- **Database (`docker-compose.yml`)**: Microsoft SQL Server 2022 in Docker on `localhost:1433`

## Local Development Setup

### 1. Start MSSQL Database
```bash
docker compose up -d
```
*(If upgrading from the earlier Stripe schema, drop and recreate `PaymentGatewayDb` so EF Core creates the PayHere columns and LKR seed products.)*

### 2. Configure & Run .NET 8 Backend
In `sandbox.payhere.lk`, go to **Integrations** to get your **Merchant ID** and **Merchant Secret** (add `localhost` or your domain if prompted).
```bash
cp backend/appsettings.Development.json.example backend/appsettings.Development.json
```
Edit `backend/appsettings.Development.json` with your `MerchantId`, `MerchantSecret`, and MSSQL password, then run:
```bash
cd backend
dotnet run
```

### 3. Expose `notify_url` for Webhooks (Optional for local webhook delivery)
PayHere sends `notify_url` POST callbacks from its servers, so to receive `PAID` status updates locally, expose port `5216` using `ngrok` or `cloudflared`:
```bash
ngrok http 5216
```
Set `PayHere:NotifyUrl` in `backend/appsettings.Development.json` to `https://<your-ngrok-url>/api/webhooks/payhere`.

### 4. Run Next.js Frontend
```bash
cd frontend
npm run dev
```
Open `http://localhost:3000`.
