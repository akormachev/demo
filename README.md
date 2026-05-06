# Hacker News Best Stories API

A small ASP.NET Core 8 minimal API that returns the top *n* current Hacker News best stories, sorted by score descending.

## Prerequisites

- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) (8.0.100 or later).
- Outbound HTTPS access to `https://hacker-news.firebaseio.com`.

## Run

From the repo root:

```bash
dotnet run --project src/HackerNewsBestStories --launch-profile http
```

The API listens on `http://localhost:5223` by default (see [launchSettings.json](src/HackerNewsBestStories/Properties/launchSettings.json)). 
Swagger UI is available at `http://localhost:5223/swagger` in the `Development` environment.

Example request:

```bash
curl http://localhost:5223/best-stories/10
```

Example response (truncated):

```json
[
  {
    "title": "A uBlock Origin update broke YouTube, here's how to fix it",
    "uri": "https://example.com/ublock-fix",
    "postedBy": "alice",
    "time": "2026-05-06T01:42:11+00:00",
    "score": 412,
    "commentCount": 198
  }
]
```

## Test

```bash
dotnet test
```

The test project (`tests/HackerNewsBestStories.Tests`) covers:

- Endpoint validation and the JSON wire shape (via `WebApplicationFactory<Program>`).
- `BestStoriesService` ordering, caching, and short-circuit behaviour (Moq against `IHackerNewsGateway`).
- `HackerNewsClient` wire→domain mapping and filtering of non-story / deleted items (via a fake `HttpMessageHandler`).

## API

### `GET /best-stories/{n}`

Returns up to `n` of the current HN best stories, sorted by score descending.

| Parameter | Location | Type | Constraint | Description |
| --- | --- | --- | --- | --- |
| `n` | route | int | `1..500` inclusive | Number of stories to return. The HN best-stories feed is capped around 500 entries. |

Responses:

- `200 OK` — JSON array of stories with fields `title`, `uri` (nullable), `postedBy`, `time` (ISO‑8601 with offset, e.g. `2026-05-06T01:42:11+00:00`), `score`, `commentCount`.
- `400 Bad Request` — Problem details body when `n` is outside `[1, 500]`.
- `404 Not Found` — When `n` is not an integer (rejected by the `:int` route constraint).

## Project layout

```
src/HackerNewsBestStories/
  Program.cs
  Api/                 # presentation: endpoint + wire DTO
  Application/         # use case + ports + domain
  Infrastructure/      # typed HttpClient adapter for the HN Firebase API
tests/HackerNewsBestStories.Tests/
```

## Assumptions

- **Pre-sorted feed.** HN's `beststories.json` is already roughly score-descending, but we re-sort defensively after fetching items so the contract holds regardless of feed drift or out-of-order item completion.
- **Cache TTLs.** 60s for the ID list and 5min for individual items.
- **Single instance.** The cache is in-process; running multiple replicas multiplies outbound HN traffic by the replica count. See enhancements below.

## Enhancements with more time

- **Pre-warm the cache.** Add an `IHostedService` that fetches the IDs and the top-N items at startup and refreshes them on the cache TTL, so user requests never hit a cold miss.
- **Strict single-flight.** If cold-start stampedes ever become measurable under load, wrap the cache factories in `Lazy<Task<T>>` per key so concurrent misses share one outbound call.
- **Distributed cache.** Swap `IMemoryCache` for `IDistributedCache` (Redis) so multi-instance deployments don't multiply outbound HN traffic by the replica count.
- **Per-IP rate limiting.** `AddRateLimiter` with a fixed-window or token-bucket policy to protect the service from abusive callers.
- **Observability.** Structured logging via `ILogger` is already in place; add OpenTelemetry traces/metrics (HTTP server, `HttpClient`, cache hit/miss counters) and export to OTLP.
