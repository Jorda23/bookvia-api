# Bookvia API

Bookvia API is a .NET 10 and PostgreSQL service for service listings, opening hours, and appointment booking.

## Project layout

Features are grouped by business capability. Each feature owns its endpoints, request and response contracts, handlers, and validators where those apply.

```text
Features/
  Appointments/
    Handlers/
    Requests/
    Responses/
    Validators/
    AppointmentsEndpoints.cs
  BusinessHours/
  Services/
Infrastructure/
  Persistence/DatabaseMigrator.cs
  Security/AdminAuthorization.cs
Migrations/
  <timestamp>_<description>.sql
```

The appointment feature separates reading, creating, and updating appointments into individual handlers. `Program.cs` configures PostgreSQL, applies migrations, and maps the feature endpoints.

## Endpoints

| Method | Path | Access | Description |
| --- | --- | --- | --- |
| GET | `/services` | Public; admin sees all services | Lists active services for customers. An admin can list active and inactive services. |
| GET | `/business_hours` | Public | Returns weekly opening hours. |
| GET | `/appointments` | Public availability; admin full records | Checks busy slots or loads appointment details. |
| POST | `/appointments` | Public | Creates a pending booking. |
| PATCH | `/appointments?id=eq.<uuid>` | Admin | Changes status, deposit-paid state, or reminder timestamp. |
| GET | `/health` | Public | Liveness check. |

Admin requests must send `Authorization: Bearer <BOOKVIA_ADMIN_TOKEN>`. Without a valid token, appointment reads return only `starts_at`, `ends_at`, and `status`; customer details and update operations are protected.

### Services and business hours

`GET /services` returns active services to public callers. A valid admin token allows listing inactive services too. Optional query values are `active=eq.true`, `active=eq.false` (admin only), and `order=name.asc`, `name.desc`, `price.asc`, `price.desc`, or `duration_minutes.asc`.

`GET /business_hours` returns rows ordered by weekday. Use `order=day_of_week.desc` to reverse the order.

### Appointment availability

Public callers can query appointment times without receiving customer data. Filters use the PostgREST style accepted by the booking client:

```http
GET /appointments?select=starts_at,ends_at,status&starts_at=gte.2026-12-01T00:00:00Z&starts_at=lt.2027-01-01T00:00:00Z&status=in.(pending,confirmed)&order=starts_at.asc
```

Supported filters are `id=eq.<uuid>`, `starts_at=gte.<timestamp>`, `starts_at=lt.<timestamp>`, `starts_at=eq.<timestamp>`, `status=eq.<status>`, and `status=in.(pending,confirmed)`. Supported statuses are `pending`, `confirmed`, `cancelled`, and `completed`. Public queries only return pending or confirmed appointments and only the three availability fields. Admin callers can read full appointment details; results are capped at 1,000 rows.

### Create a booking

Send the service, customer contact details, and start time. The server gets the service duration and deposit percentage from the database, creates the end time, and sets the initial status and deposit state.

```http
POST /appointments
Content-Type: application/json

{
  "service_id": "00000000-0000-0000-0000-000000000001",
  "customer_name": "Ana Perez",
  "customer_email": "ana@example.com",
  "customer_phone": "5551234567",
  "starts_at": "2026-12-20T15:00:00Z",
  "notes": null
}
```

Successful requests return `201 Created`. Invalid input returns `400`, unavailable services return `422`, and a time that overlaps an existing pending or confirmed appointment returns `409`.

### Update an appointment

Only these fields can be changed through PATCH: `status`, `deposit_paid`, and `reminder_sent_at`. Status accepts `pending`, `confirmed`, `cancelled`, or `completed`. The reminder value must be an ISO 8601 timestamp or `null`.

```http
PATCH /appointments?id=eq.00000000-0000-0000-0000-000000000001
Authorization: Bearer <BOOKVIA_ADMIN_TOKEN>
Content-Type: application/json

{
  "status": "confirmed",
  "deposit_paid": true
}
```

Successful updates return `204 No Content`. Payment processing and automatic email or reminder delivery are not implemented; the API only records the deposit and reminder state.

## Configuration

| Setting | Purpose |
| --- | --- |
| `DATABASE_URL` | PostgreSQL URL. If set, it takes precedence over the connection string. |
| `ConnectionStrings__DefaultConnection` | PostgreSQL connection string used when `DATABASE_URL` is not set. |
| `BOOKVIA_ADMIN_TOKEN` | Secret bearer token for admin service listing, full appointment reads, and PATCH requests. |

Local development defaults are in `appsettings.Development.json`. Set a strong admin token in your shell or deployment secrets. Do not commit real database credentials or expose the admin token in a browser bundle.

## Run locally

Start only PostgreSQL with Docker Compose:

```sh
docker compose up -d postgres
```

Set `BOOKVIA_ADMIN_TOKEN`, then run the API:

```sh
dotnet run --project Bookvia.Api.csproj --launch-profile http
```

The API listens at `http://localhost:5273`; check `http://localhost:5273/health`.

To run the API and PostgreSQL together in containers:

```sh
docker compose up --build
```

The API container listens on port `5000` on the host.

## Database migrations

Versioned SQL migrations live in the root `Migrations` directory and are copied to the application output. At startup, `DatabaseMigrator` acquires a PostgreSQL advisory lock, applies unapplied files in filename order within a transaction, and records each version in `bookvia_schema_migrations`. Name new files with a sortable timestamp and description, for example `20261209120000_AddAppointmentField.sql`.

The initial migration creates the services, business-hours, and appointments tables, adds the overlap constraint, and inserts example services and hours. The database account must be allowed to create tables and enable the `btree_gist` extension.

## Security and integration notes

The admin token protects this API's routes. It does not change Supabase Data API permissions or RLS policies. If the same database is exposed through Supabase, configure and verify RLS separately.

The separate Bookvia web app currently uses the Supabase JavaScript client directly. It will not call this .NET API until its data access is changed to use these routes. Keep the admin token on a trusted server-side proxy or replace it with an authenticated admin session before connecting browser admin actions.
# bookvia-api
