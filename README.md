# WhoOrderWhat demo

**Try it: https://whoorderwhatdemo.ammaarzaki.com**

Small businesses take orders in direct messages, and copying them out by hand is slow. Paste a message, and
WhoOrderWhat uses Qwen3 to pull out the customer, products, services, dates and notes. You check the result, save it as an
order, and download an invoice.

![Reviewing an order extracted from a message](docs/images/review-order.jpg)

This is the public demo version. There is no login: each visitor gets a private copy of a fictional bakery.

**Built with** .NET 10, Angular 21 with Angular Material, PostgreSQL with EF Core, and Qwen3.

## Run it locally

You need the .NET 10 SDK, Node 24 or later, Docker, and [Ollama](https://ollama.com).

```sh
ollama pull qwen3:8b
docker compose up -d
dotnet run --project src/WhoOrderWhat.WebApi --launch-profile http
```

In a second terminal:

```sh
cd src/WhoOrderWhat.Client/WhoOrderWhatUI
npm ci
npm start -- --port 4300
```

Open http://localhost:4300. The API creates its database tables on first run, and its Swagger page is at
http://localhost:5026/swagger. The first extraction is slow while Ollama loads the model.

## How it fits together

```mermaid
flowchart LR
    UI[Angular app] --> API[WebApi]
    API --> Service
    Service --> Repository --> DataAccess --> DB[(PostgreSQL)]
    Service --> Client
    Client --> AI[Qwen3]
    Client --> TS[Cloudflare Turnstile]
```

`Shared` holds the models and interfaces that the other projects use. The AI sits behind one interface,
`IExtractionClient`, with two versions: Qwen3 8B on Ollama for development, and Qwen3 14B on OpenRouter for the hosted demo.

The code and API say **Solution** where the screens say **Service**, so that the business's services are not confused
with the service layer. [GLOSSARY.md](GLOSSARY.md) defines the terms, and [docs/adr](docs/adr) records why the bigger
decisions were made.

## Protecting a public AI demo

| Risk | Protection |
|---|---|
| Visitors seeing or changing each other's data | A private workspace per visitor, enforced by database query filters |
| Running up the AI bill | Daily limits per visitor, per network and for the whole site, plus prepaid credit |
| Bots | Cloudflare Turnstile, checked on the server |
| Oversized requests | 1,000 characters per message, a capped AI reply, and a 64 KB request limit |
| Filling the database | 200 records of each type per workspace, deleted after 24 idle hours |

The app refuses to start outside development unless its bot check and keys are configured. Messages are not stored or
logged, and network addresses are stored only as keyed hashes.

## Tests

```sh
dotnet test tests/WhoOrderWhat.UnitTests          # some need the docker compose database
dotnet test tests/WhoOrderWhat.OllamaEvalTests    # runs real messages through Qwen on Ollama
cd src/WhoOrderWhat.Client/WhoOrderWhatUI && npm test -- --watch=false
```

Tests that need PostgreSQL or Ollama are skipped when it is not running. GitHub Actions runs the first and last suites on
every change.

## Deploying

The app ships as one container on Azure Container Apps. [docs/deploy.md](docs/deploy.md) covers the setup.
