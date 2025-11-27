## Quick orientation — MangystauJobMarket

This file gives focused, actionable guidance for an AI coding agent working in this repository.

- Project type: ASP.NET Core minimal app (net8.0) that serves a static front-end from `wwwroot/` and exposes a small API controller.
- Entry point: `Program.cs` (minimal hosting). Static files served via `UseDefaultFiles()` / `UseStaticFiles()` and API routes are mapped with `MapControllers()`.

Key files and where to look
- `Program.cs` — app startup and service registration (IHttpClientFactory, controllers, logging).
- `Properties/Controllers/AiController.cs` — primary server-side AI integration. Endpoint: POST `/api/ai/ask`.
- `wwwroot/index.html` and `wwwroot/js/script.js` — single-page UI and the client code that POSTs to `/api/ai/ask`.
- `Properties/launchSettings.json` — development URLs and run profiles (useful when debugging or running with `dotnet run`).
- `MangystauJobMarket.csproj` — target framework (net8.0). There are no additional NuGet packages.

Big-picture architecture and intent
- The site is a mainly static front-end (HTML/JS/CSS) hosted by ASP.NET Core. The app exposes a single controller-based API for AI-powered replies.
- The AI controller prefers OpenAI (when `OPENAI_API_KEY` is set) and falls back to Hugging Face (when `HF_TOKEN` and `HF_MODEL` are set).
- The front-end does a simple POST of JSON { text: string } to `/api/ai/ask` and expects JSON { reply: string }.

Important implementation details and conventions
- Controller location is non-standard: it's under `Properties/Controllers/AiController.cs` (not at a top-level `Controllers/`). Search for `AiController` if you can't find it in the usual place.
- Environment variables used by the AI code:
  - `OPENAI_API_KEY` — preferred (calls OpenAI chat completions: `gpt-3.5-turbo`).
  - `HF_TOKEN` — Hugging Face API key (fallback).
  - `HF_MODEL` — optional model name for Hugging Face (defaults to `gpt2`).
- HTTP client usage: the controller uses `IHttpClientFactory` with a 30s timeout and `Bearer` auth headers.
- Responses and error shapes: success -> { reply: string }; errors -> status code with an object like { error: string, detail?: string }.
- Logging via injected `ILogger<AiController>`; errors are logged before returning HTTP 500s.

Developer workflows (exact, reproducible commands)
- Run locally (PowerShell):
  - Temporary env var + run: `$env:OPENAI_API_KEY="<key>"; dotnet run`
  - If using Hugging Face instead: `$env:HF_TOKEN="<token"; $env:HF_MODEL="<model>"; dotnet run`
  - You can also rely on profiles in `Properties/launchSettings.json` (ports: e.g. http://localhost:5165).
- Build: `dotnet build`
- Run without env vars (front-end still serves static content): `dotnet run` — AI endpoint will return an error asking for `OPENAI_API_KEY` or `HF_TOKEN`.
- Quick API test (PowerShell curl-like):
  - `$body = @{ text = 'Сәлем, біз туралы қысқаша жаз' } | ConvertTo-Json; Invoke-RestMethod -Uri http://localhost:5165/api/ai/ask -Method Post -ContentType 'application/json' -Body $body`

Where to make front-end changes
- `wwwroot/index.html` — primary HTML shell (Kazakh language content). The AI chat UI markup lives here.
- `wwwroot/js/script.js` — client-side logic that posts to `/api/ai/ask`. Modify this if you need richer client behavior, streaming, or error handling.
- Static assets (CSS/JS) live under `wwwroot/css` and `wwwroot/js` — edit them in place.

Security and operational notes
- No authentication is enforced on the API; adding auth is a deliberate change (and will require frontend updates).
- Secrets must be provided via environment variables. The controller errors if neither OpenAI nor HF tokens are available.
- The controller uses third-party APIs directly from the server process; be mindful of rate limits and costs.

Useful examples from the repo
- Endpoint example: client `fetch("/api/ai/ask", { method: 'POST', body: JSON.stringify({ text }) })` in `wwwroot/js/script.js`.
- Server-side example: look for `Environment.GetEnvironmentVariable("OPENAI_API_KEY")` in `Properties/Controllers/AiController.cs` to see the fallback logic and response parsing.

Low-risk improvements an agent may attempt
- Add README.md with run instructions and env var notes.
- Move controllers into a `Controllers/` folder if you refactor (update namespaces accordingly).
- Add small integration test that POSTs to `/api/ai/ask` using mocked HttpClientFactory (keep tests isolated from real API keys).

If anything in this summary looks incomplete or unclear, tell me which area you want expanded (example: exact debug steps in Visual Studio, adding CI checks, or adding a mockable service layer for AI calls) and I will update the file.
