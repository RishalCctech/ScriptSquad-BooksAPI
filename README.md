# ScriptSquad-BooksAPI

A REST API for books, built to learn the full DevOps path: Git, API tests, login, Docker, CI/CD and AWS.

See [docs/PLAN.md](docs/PLAN.md) for the stack and phases. Progress is tracked in the [issues](https://github.com/RishalCctech/ScriptSquad-BooksAPI/issues).

## Run it

You need the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0).

```powershell
dotnet run --project src/BooksApi --launch-profile http
```

Open http://localhost:5062. Press Ctrl+C to stop.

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
