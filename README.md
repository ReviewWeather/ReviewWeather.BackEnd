# ReviewWeather: backend

[![CI/CD](https://github.com/ReviewWeather/ReviewWeather.BackEnd/actions/workflows/ci.yml/badge.svg?branch=master)](https://github.com/ReviewWeather/ReviewWeather.BackEnd/actions/workflows/ci.yml)

**ReviewWeather shows a team how its code reviews are going.** It copies pull requests and reviews from GitHub into its own database, so a team lead can see the state of the work in one place.

This repository contains the .NET API. The React app is in [ReviewWeather.FrontEnd](https://github.com/ReviewWeather/ReviewWeather.FrontEnd).

![The page of one repository, with its pull requests](docs/images/repository-page.png)
<sub>The screenshot shows sample data.</sub>

## The problem

A pull request that waits for days blocks its author and gets harder to merge. GitHub shows each pull request well, but it's hard to see the bigger picture: how long do reviews take, and does the same person review everything?

## The solution

ReviewWeather collects the data that answers those questions. It measures **the process, not the people**: there are no rankings of developers.

| Works today | Planned |
|---|---|
| Track any GitHub repository the token can read | Median time to first review and to merge, per week |
| Copy its pull requests and reviews with one click | How reviews are shared across the team |
| See which pull requests wait for a review, and for how long | Automatic daily sync |
| See every pull request and its state | User accounts |
| Automatic deploy after every merge | |

## Tech stack

| Area | Technology |
|---|---|
| API | .NET 10, ASP.NET Core |
| Database | PostgreSQL, Entity Framework Core |
| GitHub data | Octokit |
| Tests | xUnit, Testcontainers |
| Delivery | Docker, GitHub Actions, Azure Container Apps, Neon |

## Architecture

```mermaid
flowchart LR
    Browser --> API["ReviewWeatherAPI<br/>controllers, errors, password"]
    API --> App["Application<br/>services and rules"]
    App --> Domain["Domain<br/>entities"]
    Infra["Infrastructure"] -. implements interfaces of .-> App
    Infra --> DB[(PostgreSQL)]
    Infra --> GitHub["GitHub API"]
```

The code follows **clean architecture**. The Application layer only knows interfaces such as `IGitHubGateway`, so the tests can replace GitHub with a fake one.

### Decisions worth a look

- **A sync saves everything or nothing.** All changes go into one save at the end, so an error halfway leaves the old data untouched. Running it twice creates no duplicates. See [`SyncService`](ReviewWeather.Application/Services/SyncService.cs).
- **GitHub's IDs are the primary keys.** Renamed users and repositories keep their history.
- **Clear errors.** When GitHub's request limit is reached, the API answers `503` and says when to try again. See [`ApiExceptionHandler`](ReviewWeatherAPI/ExceptionHandling/ApiExceptionHandler.cs).
- **Tests use a real PostgreSQL**, started in Docker for the test run, because an in-memory database behaves differently.

## API

| Method | Address | What it does |
|---|---|---|
| `POST` | `/api/repositories/add` | Start tracking a repository |
| `GET` | `/api/repositories` | List the repositories |
| `GET` | `/api/repositories/{id}` | Get one repository |
| `POST` | `/api/repositories/{id}` | Sync its pull requests and reviews from GitHub |
| `POST` | `/api/repositories/sync` | Sync every tracked repository |
| `GET` | `/api/repositories/{id}/pull-requests` | List its pull requests |
| `GET` | `/api/repositories/{id}/waiting-pull-requests` | List the ones nobody has reviewed yet, oldest first |

## Run it on your computer

You need Docker, the .NET 10 SDK and a [GitHub token](https://github.com/settings/personal-access-tokens/new) with access to public repositories.

**1. Get both repositories.** Docker Compose expects them next to each other, with these folder names:

```bash
git clone https://github.com/ReviewWeather/ReviewWeather.BackEnd.git ReviewWeather
git clone https://github.com/ReviewWeather/ReviewWeather.FrontEnd.git reviewweather.frontend
cd ReviewWeather
```

**2. Add your token.** Create a file called `.env` in the `ReviewWeather` folder. Git ignores it.

```
GITHUB_TOKEN=your_token
```

The database command in step 4 reads the token from .NET's user secrets instead:

```bash
dotnet user-secrets set "GitHub:Token" "your_token" --project ReviewWeatherAPI
```

**3. Start everything:**

```bash
docker compose up -d --build
```

**4. Create the tables.** The first command is only needed if you don't have `dotnet ef` yet.

```bash
dotnet tool install --global dotnet-ef
dotnet restore
dotnet ef database update --project ReviewWeather.Infrastructure --startup-project ReviewWeatherAPI
```

Open the app at <http://localhost:3000>, or try the API in Swagger at <http://localhost:8080/swagger>.

## Run the tests

Docker must be running. The tests need no token and no database of your own.

```bash
dotnet test ReviewWeather.slnx
```

## From merge to live

```mermaid
flowchart LR
    Merge["Merge to master"] --> Test["Build and test"] --> Image["Build one image:<br/>API + React"] --> Migrate["Update the database"] --> Live["Start the new version<br/>on Azure"]
```

Every pull request is built and tested. After a merge, [the workflow](.github/workflows/ci.yml) also deploys it. GitHub logs in to Azure with OpenID Connect, so no Azure password is stored.

The live site is protected by a password, because there are no user accounts yet.

## License

[Apache License 2.0](LICENSE.txt)
