# Verus Company Portal

A .NET 10 Web API for managing companies, with an Angular 22 frontend.

> Current state: project scaffolding. No company features yet.

## Run with Docker

Needs only Docker.

```bash
docker compose up --build
```

- Frontend: http://localhost:4200
- API: http://localhost:5000

Docker serves HTTP only. For HTTPS, run the API without Docker.

## Run without Docker

Needs the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) and [Node.js 24](https://nodejs.org/) (`nvm install && nvm use`).

**Backend**

```bash
dotnet dev-certs https --trust   # once, to trust the local HTTPS certificate
cd backend/src/CompanyPortal.Api
dotnet run
```

The API listens on http://localhost:5000 and https://localhost:7000.

**Frontend**, in a second terminal:

```bash
cd frontend
npm ci
npm start
```

Open http://localhost:4200. Requests to `/api` are forwarded to the backend.

## Tests and lint

```bash
dotnet test backend/CompanyPortal.slnx

cd frontend
npm test -- --watch=false
npm run lint
npm run format:check   # npm run format to fix
```

## Project structure

```
backend/
  src/
    CompanyPortal.Api/             HTTP layer
    CompanyPortal.Application/     use cases, DTOs, validation
    CompanyPortal.Domain/          entities and business rules
    CompanyPortal.Infrastructure/  storage
  tests/
frontend/                          Angular app
```

Dependencies point inward: Api → Application → Domain, with Infrastructure implementing Application's interfaces.

## Troubleshooting

**macOS: `403 Forbidden` from port 5000 or 7000, or "address already in use".** AirPlay Receiver uses both ports. A 403 with `Server: AirTunes` means the API isn't running and AirPlay answered instead. If the API can't start, turn AirPlay Receiver off in System Settings → General → AirDrop & Handoff.
