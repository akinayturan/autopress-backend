# AutoPress Backend Architecture

The AutoPress backend uses the layered separation from the `template.backend`
project. The template's WebDAV/Hetzner storage implementation was not adopted;
files are stored in the local `src/uploads` folder.

## Projects

```text
src/
|- AutoPress.Models/             API request/response models
|- AutoPress.Storage/            EF Core, PostgreSQL, entities, and migrations
|- AutoPress.Query.Projections/  Entity -> DTO query projections
|- AutoPress.Services/           Business rules and application services
|- AutoPress.Api.Server/         ASP.NET Core host and controllers
`- iprompt-backend/              Content generation/publishing console application
```

## Dependency Direction

```text
Api.Server -> Models
           -> Services -> Query.Projections -> Storage -> Models
           -> Storage
```

- `Models` does not reference the database or ASP.NET Core.
- `Storage` owns `AppDbContext`, entities, local file storage, and migrations.
- `Query.Projections` converts queries into DTOs by projecting in the database.
- `Services` applies business rules independently from controllers.
- `Api.Server` is the composition root for dependency injection and the HTTP pipeline.
- The `iprompt-backend` console application stays inside this backend repo under `src/`.

## PostgreSQL and Migration Rules

- All migrations are kept under `AutoPress.Storage/Migrations`.
- EF Core, EF Design, and Npgsql are pinned to compatible patch versions.
- The repo pins the local `dotnet-ef` tool through `.config/dotnet-tools.json`.
- The API does not run migrations on startup by default.
- `Database:ApplyMigrationsOnStartup` should only be enabled in a controlled environment.
- For production, generate idempotent SQL first and apply it after taking a backup.
- After entity changes, always run `scripts/migrations.sh check`.

Commands:

```bash
./scripts/migrations.sh add AddCategories
./scripts/migrations.sh check
./scripts/migrations.sh script artifacts/migrations.sql
./scripts/migrations.sh update
```

The `update` command changes the database. In production, prefer reviewing the
generated SQL script instead of running it directly.

## Local Uploads

Default settings:

```json
{
  "Uploads": {
    "RootPath": "../uploads",
    "RequestPath": "/uploads"
  }
}
```

A relative `RootPath` is resolved against the `AutoPress.Api.Server` content root.
Uploaded files are stored as `../uploads/yyyy/MM/<guid>.<ext>` under `src/uploads`
and served from
`/uploads/...`. Folder contents are not committed to git; only `.gitkeep` is tracked.

Storage access sits behind `IFileStorage`. If S3 or WebDAV is needed later, a new
implementation can be added without changing the existing local storage behavior.

## Application Configuration

- `database`: PostgreSQL connection string
- `jwt`: symmetric key for JWT signing
- `hash`: signing/hash key
- `lightViewer:baseUrl`: light viewer endpoint
- `smtp:*`: SMTP configuration
- `surf:ipBypass:all`: surf IP bypass list
- `Database:ApplyMigrationsOnStartup`: defaults to `false`
- `Uploads:RootPath`: physical folder or path relative to the content root
- `Uploads:RequestPath`: public URL prefix
- `Cors:Origins`: origin list for Next.js and the Vite admin

Environment variable example:

```bash
database='Host=localhost;Port=5432;Database=autopress;Username=autopress;Password=autopress'
Uploads__RootPath='../uploads'
```

## Frontend Boundaries

- Public site: Next.js + React; SSR/SSG and SEO metadata are managed in the public application.
- Admin: React + Vite; can be deployed separately through the API.
- Bootstrap/Sass/styled-components are frontend preferences and do not affect backend layers.
