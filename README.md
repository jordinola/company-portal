# Verus Company Portal

A .NET 10 Web API for managing companies, with an Angular 22 frontend.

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

## Web UI

An Angular app at http://localhost:4200, with one page for adding and browsing companies.

### Add a company

Enter a company name and website URL. The form checks for missing values, name length (3 to 100 characters), URL length (up to 2048) and a leading `http://` or `https://`. The API checks everything else, including [relevance](#how-relevance-works), and its message appears under the field it rejected. After a successful submission the form clears and the list returns to page 1.

### Browse companies

The table shows each company's name, website and date added, 10 per page, newest first. The heading shows the total count.

- **Search** runs 300 ms after you stop typing and orders results by relevance.
- **Sort** by clicking a column header. Click it again to reverse the order. A new search clears the sort.
- **Delete** asks for confirmation in the row.

If the list fails to load, a Retry button appears.

### Accessibility

Form errors are linked to their fields, and focus moves to the first invalid one. Sorted columns set `aria-sort`, and keyboard focus is kept when delete buttons are swapped for the confirmation.

## API

Try it in Swagger UI at http://localhost:5000/swagger.

| Request | Success | Errors |
|---|---|---|
| `POST /api/companies` | 201, `Location` header | 400 |
| `GET /api/companies` | 200 | 400 |
| `GET /api/companies/{id}` | 200 | 400 (not a GUID), 404 |
| `DELETE /api/companies/{id}` | 204 | 400 (not a GUID), 404 |

`GET /api/companies` takes optional parameters, which combine:

- `name`: partial company name, ignoring case and accents
- `domain`: partial website domain, so `example.com` finds `www.example.com`
- `search`: matches name or domain, ignores accents, tolerates small typos, and orders by relevance (otherwise newest first). Domain endings such as `.com` only count if the term includes a dot
- `sortBy`: `name`, `domain` or `createdAt`, replacing the default order
- `sortDirection`: `asc` (default) or `desc`
- `page` (from 1) and `pageSize` (1 to 100, default 10)

```bash
# Create (201)
curl -i http://localhost:5000/api/companies \
  -H 'Content-Type: application/json' \
  -d '{"name":"Acme Widgets","websiteUrl":"https://www.acme.com"}'

# Rejected: the name has nothing to do with the website (400)
curl -i http://localhost:5000/api/companies \
  -H 'Content-Type: application/json' \
  -d '{"name":"Acme Widgets","websiteUrl":"https://www.example.com"}'

# List (200)
curl -i http://localhost:5000/api/companies

# Filter (200)
curl -i 'http://localhost:5000/api/companies?name=acme&domain=acme.com'

# Search (200)
curl -i 'http://localhost:5000/api/companies?search=widgts'

# Sort and page (200)
curl -i 'http://localhost:5000/api/companies?sortBy=name&sortDirection=desc&page=1&pageSize=5'

# Delete, using an id from the responses above (204, or 404 if unknown)
curl -i -X DELETE http://localhost:5000/api/companies/00000000-0000-0000-0000-000000000000

# One company, using an id from the responses above (200, or 404 if unknown)
curl -i http://localhost:5000/api/companies/00000000-0000-0000-0000-000000000000
```

A list looks like `{"items": [...], "totalCount": 1, "page": 1, "pageSize": 10}`, where `totalCount` counts every match. No matches is a 200 with an empty `items`.

Errors are [problem details](https://www.rfc-editor.org/rfc/rfc9457), with validation messages by field:

```json
{
  "title": "One or more validation errors occurred.",
  "status": 400,
  "errors": {
    "name": ["Company name does not appear to be related to the website domain 'example.com'."]
  }
}
```

## Validation

- **Name:** 3 to 100 characters, ignoring surrounding spaces.
- **Website URL:** an absolute `http` or `https` URL with a domain name (no IP addresses, no credentials).
- **Relevance:** the name must match the website's domain.

### How relevance works

The name is lowercased and stripped of accents, punctuation, `the`/`and`/`of` and legal suffixes such as `Inc` or `LLC`. Common words such as `bank` or `global` don't count on their own. It is compared with the main part of the domain (`www.acme-widgets.co.uk` → `acmewidgets`; subdomains are ignored). An exact match passes, and so does any one of these:

| Check | Name → domain |
|---|---|
| The domain starts or ends with the whole name (4+ characters) | `Acme` → `getacme.com` |
| The domain is the name's first word or words (3+ characters) | `Acme Widgets` → `acme.com` |
| The domain is one of the name's words (4+ characters) | `Bank of Siena` → `siena.it` |
| The domain starts or ends with the first word (4+ characters) | `Smith Plumbing` → `smithservices.com` |
| The domain is the name's initials (`&` may be read as `n`) | `International Business Machines` → `ibm.com`, `Johnson & Johnson` → `jnj.com` |
| The spelling is at least 80% similar (names of 6+ characters) | `Flickr` → `flicker.com` |

It makes no network calls, so it is fast and predictable. The known limit: brands whose domain looks unrelated (`Alphabet` → `abc.xyz`) are rejected. The rule sits behind `INameRelevancePolicy`, so a check that reads the website's content could replace or extend it.

## Design notes

- **Storage** is in memory, behind `ICompanyRepository`. A database means writing one new implementation and changing its registration. Data is lost on restart.
- **Contracts:** each backend build writes `backend/openapi.json`, and the frontend's types and API calls are generated from it with `ng-openapi-gen`, so a renamed field becomes a compile error. After changing the API:

  ```bash
  dotnet build backend/CompanyPortal.slnx
  cd frontend && npm run generate:api   # npm run check:api fails if the generated code is stale
  ```
- **CORS** allows only the origins in `Cors:AllowedOrigins`. It restricts browsers; it is not access control.
- **Authentication** is not part of the exercise. It would be added with JWT bearer tokens: reads stay public, creating or deleting a company requires a signed-in user.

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
frontend/
  src/app/
    core/api/                      API client generated from openapi.json
    features/companies/            page, form, list and CompanyService
```

Dependencies point inward: Api → Application → Domain, with Infrastructure implementing Application's interfaces.

## Troubleshooting

**macOS: `403 Forbidden` from port 5000 or 7000, or "address already in use".** AirPlay Receiver uses both ports. A 403 with `Server: AirTunes` means the API isn't running and AirPlay answered instead. If the API can't start, turn AirPlay Receiver off in System Settings → General → AirDrop & Handoff.
