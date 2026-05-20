# Student Budget Management System

An ASP.NET Core MVC web application for students to track expenses, manage budgets, monitor savings goals, and get finance help from an AI chatbot.

## Features

- User authentication with ASP.NET Core Identity
- Expense tracking with category-wise records
- Monthly budget management and remaining balance view
- Category budgets and monthly summary dashboard
- Recurring expense management
- Savings goal tracking
- Profile management
- In-app AI assistant (`/Chat`) with:
  - live context from your budget and expenses
  - OpenRouter/OpenAI-compatible/Groq/Ollama providers
  - local fallback rules when LLM is unavailable

## Tech Stack

- ASP.NET Core MVC (`net10.0`)
- Entity Framework Core
- SQLite (`app.db`)
- Razor Views + Bootstrap

## Prerequisites

- .NET SDK `10.0.300` (see `global.json`)
- macOS/Linux/Windows terminal

> If your system has a different default SDK, this project includes `run.sh` that sets `DOTNET_ROOT` to `$HOME/.dotnet` before running.

## Getting Started

### 1) Clone and enter project

```bash
git clone <your-repo-url>
cd StudentBudgetSystem
```

### 2) Restore dependencies

```bash
dotnet restore
```

### 3) Run database migrations (if needed)

```bash
./migrate.sh
```

### 4) Run the app

Option A (recommended in this repo):

```bash
./run.sh
```

Option B:

```bash
dotnet run --launch-profile http
```

By default, app runs at `http://localhost:5134`.

## Chatbot Configuration

The chatbot reads settings from `Chatbot` config section (`appsettings.json`, `appsettings.Development.json`, environment variables, or user secrets).

### Key settings

- `Provider`: `openai`, `groq`, `ollama`, or `local`
- `ApiKey`: key for OpenAI-compatible providers (OpenRouter/Groq)
- `Model`: model id
- `BaseUrl`: provider base url (for OpenRouter: `https://openrouter.ai/api/v1`)
- `AssistantDisplayName`: assistant name shown in UI
- `ApplicationDisplayName`: app name used in self-description
- `OpenRouterSiteUrl`: sent as `HTTP-Referer`
- `OpenRouterAppTitle`: sent as `X-Title` and `X-OpenRouter-Title`
- `UseHardcodedMetaReplies`: controls local fallback meta responses

### Secure key setup (recommended)

```bash
dotnet user-secrets set "Chatbot:ApiKey" "YOUR_KEY_HERE"
```

Never commit API keys to git.

## Project Structure

- `Controllers/` - MVC controllers
- `Models/` - domain models + view models + chatbot options
- `Services/` - business logic (`ChatbotService`, `UserProfileService`)
- `Data/` - EF DbContext
- `Migrations/` - EF Core migrations
- `Views/` - Razor pages/views
- `wwwroot/` - static assets

## Troubleshooting

- **Port already in use (`5134`)**: stop existing process and rerun.
- **SDK not found**: install .NET 10.0.300 or update `global.json`.
- **Chatbot answers look local only**:
  - verify `Provider` is not `local`
  - verify `ApiKey` is set in active environment
  - check logs for provider/API errors

## License

This project currently has no explicit license file. Add a `LICENSE` if you plan to distribute it publicly.

