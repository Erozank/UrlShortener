# 🔗 URL Shortener

A URL shortener built with **scalability** in mind: it generates 7-character short codes from a deterministic hash, avoids collisions with a **Bloom filter in Redis**, and persists links in **ScyllaDB**, a distributed Cassandra-compatible NoSQL database. The whole infrastructure is orchestrated locally with **.NET Aspire**, so a single command spins up the API, the frontend, Redis and ScyllaDB.

---

## ✨ Features

- **Shorten URLs**: enter a long URL and get a short link like `https://host/aZ3k9Qx`.
- **Redirection**: visiting the short link returns a `302` redirect to the original URL.
- **O(1) collision detection** with a Bloom filter (RedisBloom), without hitting the database.
- **Copy to clipboard** with one click from the frontend.
- **Built-in observability**: logs, metrics and traces via OpenTelemetry, visible in the Aspire dashboard.
- **Health checks** (`/health`, `/alive`) so the orchestrator knows when the service is ready.

## 🧱 Tech stack

| Layer | Technology |
|---|---|
| Orchestration | .NET Aspire 13 (AppHost) |
| Backend | ASP.NET Core 10 · Minimal APIs · C# |
| Database | ScyllaDB (`CassandraCSharpDriver`) |
| Cache / probabilistic | Redis + RedisBloom module (`NRedisStack`) |
| Hashing | `System.IO.Hashing` (XxHash64) + Base62 |
| Frontend | React 19 · TypeScript · Vite |
| Observability | OpenTelemetry (OTLP) |
| Containers | Docker |

## 🏗️ Architecture

```mermaid
flowchart LR
    U[User] -->|browser| FE[Frontend<br/>React + Vite]
    FE -->|POST /api/shorten| API[API<br/>ASP.NET Core]
    U -->|"GET /{hash}"| API
    API -->|BF.EXISTS / BF.ADD| R[(Redis<br/>Bloom filter)]
    API -->|INSERT / SELECT| S[(ScyllaDB<br/>url_shortener.urls_by_hash)]
    AH[Aspire AppHost] -. orchestrates .-> FE
    AH -. orchestrates .-> API
    AH -. orchestrates .-> R
    AH -. orchestrates .-> S
```

The Aspire **AppHost** defines every resource ([AppHost.cs](UrlShortener.AppHost/AppHost.cs)):

- A **Redis** container with the Bloom filter module and a persistent volume.
- A **ScyllaDB** node with a persistent volume.
- An ephemeral `cqlsh` container that runs [init.cql](UrlShortener.AppHost/scylla-config/init.cql) to create the keyspace and table.
- The **API**, which waits for Redis and ScyllaDB to be available and receives their endpoints through environment variables.
- The **Vite frontend**, which proxies `/api` to the API. When published, the frontend build is served as static files from the API's `wwwroot`.

## ⚙️ How it works

### Shortening a URL

```mermaid
sequenceDiagram
    participant C as Client
    participant API
    participant BF as Redis Bloom
    participant DB as ScyllaDB
    C->>API: POST /api/shorten?url=...
    API->>API: hash = Base62(XxHash64(url) & 42 bits)
    loop up to 5 attempts
        API->>BF: does hash exist?
        alt does not exist
            API->>BF: BF.ADD hash
            API->>DB: INSERT (hash, url, created_at)
            API-->>C: 200 { shortUrl: hash }
        else possible collision
            API->>API: hash = Base62(XxHash64(url + "_" + attempt))
        end
    end
```

1. The URL is hashed with **XxHash64**, a very fast non-cryptographic hash.
2. The **42** least significant bits are kept and encoded in **Base62** (`0-9A-Za-z`) to produce a URL-safe **7-character** code.
3. The Redis **Bloom filter** is checked:
   - If the hash **definitely does not exist**, it is added to the filter and stored in ScyllaDB.
   - If it **might exist** (a real collision or a false positive), a salt is appended (`url_1`, `url_2`…) and it retries, up to 5 times.

### Redirecting

`GET /{hash}` looks up the hash in the `urls_by_hash` table (primary-key read) and returns a `302 Redirect` to the original URL, or `404` if it doesn't exist.

### Why a Bloom filter?

Checking whether a code is already taken by querying the database on every write gets expensive at scale. A Bloom filter answers in **O(1), in memory**, with one key guarantee: **it never returns false negatives**. If it says "not present", the code is safe to use. The filter is reserved on application startup ([RedisBloomInitializerHostedService](UrlShortener.Server/Services/RedisBloomInitializerHostedService.cs)) with:

- **Capacity**: 10,000,000 items
- **False positive rate**: 0.1%

A false positive only triggers a retry with a different hash, never a data error.

### Why ScyllaDB?

The access pattern is extremely simple (key-based writes and reads), with far more reads than writes. ScyllaDB offers low, predictable latency and scales horizontally by adding nodes. The data model follows a _query-first_ design:

```sql
CREATE TABLE url_shortener.urls_by_hash (
    short_hash   text,
    original_url text,
    created_at   timestamp,
    PRIMARY KEY (short_hash)
);
```

## 📡 API

| Method | Route | Description | Response |
|---|---|---|---|
| `POST` | `/api/shorten?url={url}` | Generates a short code for the URL | `200 { "shortUrl": "aZ3k9Qx" }` |
| `GET` | `/{shortHash}` | Redirects to the original URL | `302` · `404` |
| `GET` | `/health` · `/alive` | Health checks (development only) | `200` |

Example:

```bash
curl -X POST "https://localhost:7xxx/api/shorten?url=https://github.com"
```

## 🚀 Running locally

### Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- [Aspire CLI](https://learn.microsoft.com/dotnet/aspire/) (optional, `dotnet run` works too)
- [Docker Desktop](https://www.docker.com/) running
- [Node.js](https://nodejs.org/) 20.19+ or 22.12+

### Steps

```bash
git clone https://github.com/Erozank/UrlShortener.git
cd UrlShortener

# With the Aspire CLI
aspire run

# or with the .NET SDK
dotnet run --project UrlShortener.AppHost
```

The **Aspire dashboard** will open, where you can reach the frontend (`webfrontend`), inspect each service's logs and traces, and check the status of the containers.

> ℹ️ The first startup may take a while as Docker images are pulled and ScyllaDB initializes.

## 📁 Project structure

```
UrlShortener/
├── UrlShortener.AppHost/          # .NET Aspire orchestration
│   ├── AppHost.cs                 # Resource definitions (Redis, ScyllaDB, API, frontend)
│   └── scylla-config/             # CQL schema initialization script
├── UrlShortener.Server/           # ASP.NET Core API
│   ├── Program.cs                 # Configuration and endpoints (Minimal APIs)
│   ├── Extensions.cs              # Service defaults: OpenTelemetry, health checks, resilience
│   ├── Repository/                # ScyllaDB data access
│   └── Services/                  # Hashing, Bloom filter and business logic
└── frontend/                      # React + TypeScript + Vite SPA
```

## 🛣️ Roadmap

- [ ] Redis read cache for the most visited URLs.
- [ ] Deduplication: return the same code if the URL was already shortened.
- [ ] Custom aliases and link expiration.
- [ ] Click analytics (count, referrer, country).
- [ ] Rate limiting on the creation endpoint.
- [ ] Unit and integration tests (Aspire testing).
- [ ] Multi-node ScyllaDB cluster and cloud deployment.
