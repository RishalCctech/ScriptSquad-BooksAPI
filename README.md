# ScriptSquad-BooksAPI

A REST API for books, built to learn the full DevOps path: Git, API tests, login, Docker, CI/CD and AWS.

See [docs/PLAN.md](docs/PLAN.md) for the stack and phases. Progress is tracked in the [issues](https://github.com/RishalCctech/ScriptSquad-BooksAPI/issues).

## Run it

You need the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0).

```powershell
dotnet run --project src/BooksApi --launch-profile http
```

Open http://localhost:5062/health. Press Ctrl+C to stop. The database is created on first start.

| Setting (environment variable) | Meaning | Default |
|---|---|---|
| `PORT` | Port to listen on | From the launch profile (5062) |
| `DB_PATH` | SQLite database file | `books.db` in the working folder |

## Endpoints

| Method | Path | Success | Errors |
|---|---|---|---|
| GET | `/v1/books` | 200 | |
| GET | `/v1/books/{id}` | 200 | 404 |
| POST | `/v1/books` | 201 | 400 |
| PUT | `/v1/books/{id}` | 200 | 400, 404 |
| DELETE | `/v1/books/{id}` | 204 | 404 |
| GET | `/health` | 200 | 503 |

Every error uses the standard `ProblemDetails` JSON format. To add a book:

```powershell
$book = @{ title = "Dune"; author = "Frank Herbert"; isbn = "978-0441013593"; publishedYear = 1965 } | ConvertTo-Json
Invoke-RestMethod http://localhost:5062/v1/books -Method Post -ContentType "application/json" -Body $book
```

## How a request flows

`Controller` (HTTP) → `Service` (rules) → `Repository` (database queries) → SQLite

After changing `Models/Book.cs`, create a migration:

```powershell
dotnet tool restore
dotnet ef migrations add <Name> --project src/BooksApi -o Data/Migrations
```

## Test it

```powershell
dotnet test
```

## Folders

| Folder | Contents |
|---|---|
| `src/BooksApi` | The API |
| `tests/BooksApi.Tests` | Automated tests |
| `bruno` | Bruno API tests (from phase 2) |
| `.github/workflows` | CI/CD pipelines (from phase 7) |
| `docs` | Project plan |

## Contributing

`main` is protected. Create a branch such as `phase-1/books-crud`, push it, and open a pull request.
