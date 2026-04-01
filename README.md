# Obituary Scraper

A config-driven .NET 8 pipeline that scrapes obituary listings from web sources and persists them to a SQL Server database. Includes a web UI to browse results with pagination.

## Requirements

- .NET 8 SDK
- SQL Server instance (local or remote)

## Projects

| Project | Purpose |
|---------|---------|
| `ObituaryScraper.Worker` | Background scraper — runs on a schedule, persists data |
| `ObituaryScraper.Web` | Razor Pages web UI — browse obituaries with pagination |

## Database Setup

The database schema is created automatically on first run via EF Core `EnsureCreatedAsync` — no manual SQL scripts needed. You only need a SQL Server instance with a login that has permission to create databases.

## Connection String (User Secrets)

Connection strings are managed via .NET User Secrets — never committed to source control. Run these once before the first launch.

**Worker:**
```bash
cd src/ObituaryScraper.Worker
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Initial Catalog=ObituaryScraper;Data Source=.;User ID=<user>;password=<password>;Encrypt=False;TrustServerCertificate=False;MultipleActiveResultSets=True;Connect Timeout=60"
```

**Web:**
```bash
cd src/ObituaryScraper.Web
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Initial Catalog=ObituaryScraper;Data Source=.;User ID=<user>;password=<password>;Encrypt=False;TrustServerCertificate=False;MultipleActiveResultSets=True;Connect Timeout=60"
```

> User secrets are loaded automatically when running via `dotnet run` (the included `launchSettings.json` sets the `Development` environment).

## Run the Scraper

```bash
cd src/ObituaryScraper.Worker
dotnet run
```

## Run the Web UI

```bash
cd src/ObituaryScraper.Web
dotnet run
```

Then open `https://localhost:<port>` in your browser.

## Scraping Configuration

Edit `src/ObituaryScraper.Worker/appsettings.json` to add or change sources:

```json
{
  "Scraping": {
    "Sources": [
      {
        "Name": "SooToday",
        "BaseUrl": "https://www.sootoday.com",
        "ListPath": "obituaries",
        "PaginationPattern": "page={page}",
        "StrategyKey": "SooToday",
        "Selectors": {
          "Item": "#category-items a.media",
          "Title": "h2.media-heading",
          "Summary": "div.media-intro",
          "Date": "time"
        }
      }
    ],
    "Defaults": {
      "DelayMs": 1000,
      "StopConditions": {
        "FromDate": "2021-01-01",
        "StopWhenOlderThanFromDate": true,
        "StopWhenDuplicateFound": true
      }
    }
  }
}
```

## Stop Conditions

The scraper stops automatically when:
- An obituary older than `FromDate` is encountered (`StopWhenOlderThanFromDate: true`)
- A duplicate URL is found in the database (`StopWhenDuplicateFound: true`)

## Tests

```bash
dotnet test
```

## Project Structure

```
src/
  ObituaryScraper.Domain/         - Entities and repository interfaces
  ObituaryScraper.Application/    - Use cases and DTOs
  ObituaryScraper.Infrastructure/ - EF Core, HTTP, HTML parsing
  ObituaryScraper.Worker/         - Scraper background service
  ObituaryScraper.Web/            - Razor Pages web UI
tests/
  ObituaryScraper.Tests/          - Unit tests
docs/
  database/                       - SQL Server setup scripts
```

<!-- ___           _,.---,---.,_
            |         ,;~'             '~;,
            |       ,;                     ;,
            |      ;                         ; 
            |     ,'                         /'
            |    ,;                        /' ;,
            |    ; ;      .           . <-'  ; |
            |__  | ;   ______       ______   ;
           ___   |  '/~"     ~" . "~     "~\'  |
           |     |  ~  ,-~~~^~, | ,~^~~~-,  ~  |
           |      |   |        }:{        | 
           |      |   l       / | \       !   |
           |      .~  (__,.--" .^. "--.,__)  ~.
           |      |    ----;' / | \ `;-
           |__     \__.       \/^\/       .__/
              ___   V| \                 / |V 
              |      | |T~\___!___!___/~T| |
              |      | |`IIII_I_I_I_IIII'| |
              |      |  \,III I I I III,/  |
              |       \   `~~~~~~~~~~'    /
              |         \   .       . <-x
              |__         \.    ^    ./
                            ^~~~^~~~^ -->
