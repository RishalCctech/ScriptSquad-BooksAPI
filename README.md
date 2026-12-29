# ScriptSquad-BooksAPI

A REST API for books, built to learn the full DevOps path: Git, API tests, login, Docker, CI/CD and AWS.

See [docs/PLAN.md](docs/PLAN.md) for the stack and phases. Progress is tracked in the [issues](https://github.com/RishalCctech/ScriptSquad-BooksAPI/issues).

## Run it

You need the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0).

The API needs a demo user, and stops at startup if it is missing. Pick a password and set these first, in the same terminal:

```powershell
$env:DEMO_USERNAME = "demo"
$env:DEMO_PASSWORD_HASH = dotnet run --project src/BooksApi --no-launch-profile -- hash-password "choose-a-password"
```

To run from Visual Studio instead, right-click the `BooksApi` project, choose **Manage User Secrets**, and put `DEMO_USERNAME`, `DEMO_PASSWORD_HASH` and `JWT_SECRET` there. They are saved outside the repo.

The API also needs a secret for signing tokens. This makes a random one:

```powershell
$bytes = New-Object byte[] 48
[Security.Cryptography.RandomNumberGenerator]::Create().GetBytes($bytes)
$env:JWT_SECRET = [Convert]::ToBase64String($bytes)
```

Then start it:

```powershell
dotnet run --project src/BooksApi --launch-profile http
```

Open http://localhost:5062/health. Press Ctrl+C to stop. The database is created on first start.

| Setting (environment variable) | Meaning | Default |
|---|---|---|
| `PORT` | Port to listen on | From the launch profile (5062) |
| `DB_PATH` | SQLite database file | `books.db` in the working folder |
| `DEMO_USERNAME` | User who can log in | None, required |
| `DEMO_PASSWORD_HASH` | Hash of that user's password, never the password itself | None, required |
| `JWT_SECRET` | Signs login tokens, at least 32 characters. Changing it cancels every token | None, required |

## Endpoints

| Method | Path | Success | Errors |
|---|---|---|---|
| GET | `/v1/books` | 200 | |
| GET | `/v1/books/{id}` | 200 | 404 |
| POST | `/v1/books` 🔒 | 201 | 400, 401 |
| PUT | `/v1/books/{id}` 🔒 | 200 | 400, 401, 404 |
| DELETE | `/v1/books/{id}` 🔒 | 204 | 401, 404 |
| POST | `/v1/auth/session/login` | 204 | 400, 401 |
| POST | `/v1/auth/session/logout` | 204 | |
| POST | `/v1/auth/token` | 200 | 400, 401 |
| GET | `/health` | 200 | 503 |

🔒 needs login. Every error uses the standard `ProblemDetails` JSON format. To log in and add a book:

```powershell
$login = @{ username = "demo"; password = "choose-a-password" } | ConvertTo-Json
Invoke-RestMethod http://localhost:5062/v1/auth/session/login -Method Post -ContentType "application/json" -Body $login -SessionVariable session
$book = @{ title = "Dune"; author = "Frank Herbert"; isbn = "978-0441013593"; publishedYear = 1965 } | ConvertTo-Json
Invoke-RestMethod http://localhost:5062/v1/books -Method Post -ContentType "application/json" -Body $book -WebSession $session
```

Login sends back a `books_session` cookie that lasts one hour. The session itself is kept in the API's memory, so logging out or restarting the API ends it.

Or use a token instead of a cookie:

```powershell
$token = (Invoke-RestMethod http://localhost:5062/v1/auth/token -Method Post -ContentType "application/json" -Body $login).accessToken
Invoke-RestMethod http://localhost:5062/v1/books -Method Post -ContentType "application/json" -Body $book -Headers @{ Authorization = "Bearer $token" }
```

A token lasts 15 minutes and cannot be cancelled earlier, because the API does not store it. If a request has both a token and a cookie, only the token counts.

## How a request flows

`Controller` (HTTP) → `Service` (rules) → `Repository` (database queries) → SQLite

After changing `Models/Book.cs`, create a migration:

```powershell
dotnet tool restore
dotnet ef migrations add <Name> --project src/BooksApi -o Data/Migrations
```

## Test it

**Unit and integration tests** (the API does not need to be running):

```powershell
dotnet test
```

**API tests with Bruno.** Install the CLI once (needs [Node.js](https://nodejs.org)):

```powershell
npm.cmd install -g @usebruno/cli@4.4.0
```

Copy `bruno/.env.example` to `bruno/.env` and put your demo password in it. Git ignores `.env`.

Start the API as shown above, then run this in a second terminal:

```powershell
cd bruno
bru.cmd run -r --env local
```

All 23 requests should pass. The tests delete the book they create, so you can run them repeatedly. On Windows, use `bru.cmd` because PowerShell may block `bru`; on macOS and Linux, use `npm` and `bru`.

To use the Bruno app instead, open the `bruno` folder as a collection and select the `local` environment.

## Folders

| Folder | Contents |
|---|---|
| `src/BooksApi` | The API |
| `tests/BooksApi.Tests` | Automated tests |
| `bruno` | Bruno API tests |
| `.github/workflows` | CI/CD pipelines (from phase 7) |
| `docs` | Project plan |

## Contributing

`main` is protected. Create a branch such as `phase-1/books-crud`, push it, and open a pull request.
