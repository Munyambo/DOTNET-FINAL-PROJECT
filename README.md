# DOTNET-FINAL-PROJECT

FINAL PROJECT RMS (Restaurant Management System)

- `backend/RMSWebApi` — ASP.NET Core Web API (.NET 10, EF Core, PostgreSQL)
- `frontend` — React + Vite
- `docker-compose.yml` — PostgreSQL container for the database

## Prerequisites

- .NET 10 SDK
- Node.js + npm
- Docker with Docker Compose
- EF Core CLI tool (once): `dotnet tool install --global dotnet-ef`

## Database setup (PostgreSQL + EF Core migrations)

All primary/foreign keys are `Guid`. Run the `docker compose` commands from the repository root and the `dotnet ef` commands from `backend`.

1. Start the PostgreSQL container (repository root):

   ```bash
   docker compose up -d
   docker compose ps        # wait until the db service is "healthy"
   ```

   This creates a container `rms-postgres` with database `RestaurantDB`
   (user `rms_user`, password `rms_password`, host port `5434`, mapped to 5432 inside the container). Data is kept in the
   `rms_pgdata` Docker volume.

2. Create the first migration **only if `backend/RMSWebApi/Migrations/` does not exist yet** (one person does this once, then commits the `Migrations/` folder). If the folder is already there, skip this step: running it again fails with "a migration with that name already exists", and using a different name would create a duplicate migration that fails with `relation ... already exists`.

   ```bash
   cd backend
   dotnet ef migrations add InitialCreate --project RMSWebApi
   ```

3. Apply the migrations to the database (from `backend`). This is the step everyone runs, including after pulling new migrations:

   ```bash
   dotnet ef database update --project RMSWebApi
   ```

4. Create the first admin (from `backend`, once). There is no endpoint that creates an Admin, so this command does it. Run it in a terminal inside the `backend` folder, **while the API is not running**, and after step 3:

   ```bash
   cd backend      # skip if you are already in backend
   dotnet run --project RMSWebApi -- create-admin <email> <password>
   ```

   For example:

   ```bash
   dotnet run --project RMSWebApi -- create-admin admin@rms.com 'Admin123!'
   ```

   - `<email>` is the login email; `<password>` must be at least 6 characters. Put the password in quotes if it contains characters like `!` or `$`.
   - Everything after the `--` is passed to the app, not to `dotnet run`.
   - It saves the admin with a salted password hash, prints `Admin admin@rms.com created. You can now log in.`, and exits. It does **not** start the API.
   - If that email already exists it prints `A user with the email ... already exists. Nothing was changed.` and changes nothing.
   - Missing or too-short arguments print the usage line.

   Then log in with that email and password (in Swagger, see below).

After you change a model later, add a new migration and update again:

```bash
dotnet ef migrations add <MigrationName> --project RMSWebApi
dotnet ef database update --project RMSWebApi
```

Useful commands:

```bash
# docker commands: run from the repository root
docker compose stop                 # stop the database (data kept)
docker compose down                 # remove the container (data kept)
docker compose down -v              # remove the container AND all data
docker exec -it rms-postgres psql -U rms_user -d RestaurantDB   # open psql

# from backend
dotnet ef database drop --project RMSWebApi   # drop the database
```

The connection string is in `backend/RMSWebApi/appsettings.json`
(`ConnectionStrings:DefaultConnection`). If you change the credentials in
`docker-compose.yml`, change them there too.

## Run the backend (ASP.NET Core Web API)

1. Set up the database (above)
2. Open `backend/RMSWebApi/RMSWebApi.slnx` in Visual Studio, choose the `http` profile and press ▶
   (or `dotnet run --project RMSWebApi` from `backend`)
3. Open Swagger to test the endpoints: http://localhost:5103/swagger
   (the raw OpenAPI document is at http://localhost:5103/openapi/v1.json)

Swagger is only available in the `Development` environment, which the `http` launch profile and `dotnet run` use by default.

### Testing the API in Swagger

1. **Register a customer:** `POST /api/Auth/Register` → Try it out → fill the body (password must be at least 6 characters) → Execute.
2. **Log in:** `POST /api/Auth/Login` with the same email and password. Copy the `token` from the response.
   (Login and Register are limited to 5 requests per minute per IP; wait a minute if you get `429`.)
3. **Authorize:** click the **Authorize** button at the top of the page, paste the token (just the token, no `Bearer ` prefix) and click Authorize. Protected endpoints now send it automatically.
4. Try the customer endpoints: `GET /api/Auth/Me`, `GET /api/Profile/GetMine`, `PUT /api/Profile/UpdateMine`.
5. IDs are Guids: copy them from earlier responses (for example the `id` returned by `Branch/Create`) into the `{id}` fields.

**Admin endpoints** (`Branch` create/update/delete, all of `Staff` and `Customer`) need a user with the role `Admin`. No endpoint creates one, so make the first admin with the `create-admin` command in step 4 of the database setup above (for example `admin@rms.com` / `Admin123!`).

Then log in as that admin in Swagger, authorize with the new token, and you can create a branch, create staff, list customers, and so on. A token lasts 3 hours; the role is stored inside it, so log in again after changing a role.

**Multi-factor authentication (MFA):** after logging in, call `POST /api/Auth/SetupMfa` and add the returned `secret` to an authenticator app (or open `GET /api/Auth/MfaQrCode` to see the QR code), then confirm with `POST /api/Auth/EnableMfa` and a 6-digit code. From then on `Login` returns `{"mfaRequired": true}` until you also send the `code`.

Rules:

- One controller per topic in `Controllers/` (e.g. `BranchController`)
- Routes: `api/[controller]` with `GetAll`, `Get/{id}`, `Create`, `Update`, `Delete/{id}`
- IDs are Guids (e.g. `3fa85f64-5717-4562-b3fc-2c963f66afa6`), not integers

## Run the backend tests

`backend/RMSWebApi.Tests` has integration tests for the endpoints (Auth incl. MFA and rate limit, Branch, Category, MenuItem, Order, Reports, Staff, Customer, Profile, CORS). They start the API in memory with an in-memory database, so **Docker and PostgreSQL are not needed**:

```bash
cd backend
dotnet test RMSWebApi.Tests
```

## Run the frontend (React + Vite)

1. Open the `frontend` folder in VS Code
2. First time only: `npm install`
3. `npm run dev` → open http://localhost:5173
4. The API must be running too (see above)

Rules:

- Pages in `src/pages/`, API calls in `src/services/` (one service per topic)
- Never call `fetch` directly in a page, always use a service
