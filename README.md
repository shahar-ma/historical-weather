# Historical Weather

An ASP.NET Core (.NET 11) and React/TypeScript application that reads dates
from a text file, fetches daily historical weather for a configured
location from the Open-Meteo archive API, caches each result as JSON, and
shows the results in a sortable table.

The configured location defaults to Dallas, TX, as required by the
exercise. Location is configuration, not identity: name, coordinates,
timezone, and units live in `src/Weather.Api/appsettings.json`.

## What it does

- Reads `src/Weather.Api/dates.txt`, one date per line, in three accepted
  formats: `MM/dd/yyyy`, `MMMM d, yyyy`, and `MMM-dd-yyyy`. Blank lines are
  skipped.
- Parses strictly with `DateTime.TryParseExact` and invariant culture, so
  a calendar-invalid date such as April 31, 2022 is reported as an invalid
  input instead of crashing or rolling over to May 1.
- For each unique valid date, returns daily minimum temperature, maximum
  temperature, and precipitation sum from Open-Meteo.
- Caches each successful upstream response as exact raw JSON under
  `src/Weather.Api/weather-data/yyyy-MM-dd.json` and serves repeat
  requests from cache. Failures and incomplete payloads are never cached.
- Exposes `GET /api/weather`, returning one entry per unique valid date
  plus a separate `invalidInputs` list. A date that fails upstream is
  reported inside its entry with `status: "error"` or `"no-data"`; only an
  unreadable dates file fails the whole request, as a 500 ProblemDetails
  response that does not leak local file paths.
- Renders a React table with loading, error with retry, invalid-date
  warning, and empty states. Date, temperature, and precipitation columns
  sort in both directions, with missing values always last.

## Prerequisites

- .NET 11 SDK
- Node.js 20.19 or later, or 22.12 or later, with npm

No API key or secrets are required. Open-Meteo's archive API is free and
unauthenticated.

## Run it

Start the backend from the repository root:

```powershell
dotnet run --project src/Weather.Api --launch-profile http
```

The API listens on http://localhost:5000. In a second terminal, start the
client:

```powershell
cd client
npm ci
npm run dev
```

Open http://localhost:5173/. The Vite dev server proxies `/api` requests
to the backend on port 5000, so the browser only talks to one origin and
no local CORS configuration is needed.

You should see three Dallas rows and a warning banner for the invalid
April 31, 2022 input. The first load fetches from Open-Meteo and writes
cache files under `src/Weather.Api/weather-data/`; later loads are served
from cache, which the backend logs show as cache hits.

To call the API directly:

```powershell
curl.exe http://localhost:5000/api/weather
```

`src/Weather.Api/Weather.Api.http` contains the same request for
one-click execution in Visual Studio.

## Tests and build

```powershell
dotnet test HistoricalWeather.sln
cd client
npm run build
```

Backend tests cover strict date parsing, file reading, the typed
Open-Meteo client request shape and cancellation behavior, cache hit,
miss, corrupt, and wrong-date paths, service aggregation with partial
upstream failure, and controller success, ProblemDetails, and
cancellation behavior.

## Configuration

The `Weather` section of `src/Weather.Api/appsettings.json` controls the
endpoint, location name, latitude, longitude, timezone, dates file path,
cache folder, and temperature and precipitation units. Options are
validated at startup, so invalid configuration fails fast with a clear
message instead of surfacing as an upstream error later.

Paths resolve relative to the API content root, so Visual Studio F5,
`dotnet run`, and a published build behave consistently. The project file
declares `dates.txt` as content copied to output and publish folders.

## Assumptions

- Units are Fahrenheit and inches for a US audience. DTO fields are named
  `minTemperatureF`, `maxTemperatureF`, and `precipitationInches` so the
  units are never ambiguous, and switching to metric is a configuration
  change.
- The timezone is explicit, `America/Chicago`, rather than Open-Meteo's
  `auto`, so daily values align to Dallas local days deterministically.
- Duplicate valid dates in the input are deduplicated, preserving input
  order.
- Fetches are sequential. With three dates that is deterministic and
  polite to a free API. Production would use bounded parallelism with
  throttling.
- The cache key is the date alone, which assumes the configured location
  has not changed. If you change the location in configuration, clear
  `weather-data/` first. A production cache key would include location.

## Project layout

```text
src/Weather.Api/
  Controllers/   GET /api/weather
  Models/        API response DTOs and the Open-Meteo payload shape
  Services/      date parsing, typed client, cache, orchestration, logging
  dates.txt      exercise input, including the invalid date
  weather-data/  generated per-date JSON cache, gitignored
tests/Weather.Api.Tests/
client/
  src/api/       response types and the fetch wrapper
  src/components/ sortable weather table
```

Public types carry XML documentation, and documentation warnings are
promoted to build errors in the API project so the documentation cannot
silently rot. Log messages use source-generated `LoggerMessage` methods
with stable event IDs grouped by component.

## Production notes

Beyond this exercise, the natural next steps would be a location-aware
cache key with expiry, bounded parallel fetching with retry and circuit
breaking, serving the built client from the API or adding an explicit
CORS policy, and integration tests against a stubbed upstream through
`WebApplicationFactory`.

### Code Coverage
```Powershell
dotnet test -c Release --coverage --coverage-settings .\CodeCoverage.runsettings --coverage-output-format cobertura --coverage-output coverage.cobertura.xml
```

### Install Report Generator
```Powershell
dotnet tool install -g dotnet-reportgenerator-globaltool
```

### Generate Coverage Html Report
```Powershell
reportgenerator -reports:"**/coverage.cobertura.xml" -targetdir:"coveragereport" -reporttypes:Html
```