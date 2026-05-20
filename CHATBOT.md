# Chatbot configuration

The assistant reads all provider and identity settings from configuration (for example `appsettings.json`, `appsettings.Development.json`, environment variables, or [.NET User Secrets](https://learn.microsoft.com/en-us/aspnet/core/security/app-secrets)).

## Secrets (recommended)

Do not commit API keys. With the project’s `UserSecretsId` in the `.csproj`, run from this directory:

```bash
dotnet user-secrets set "Chatbot:ApiKey" "YOUR_KEY_HERE"
```

Environment variables use double underscore: `Chatbot__ApiKey`.

## OpenRouter

Set `Chatbot:BaseUrl` to `https://openrouter.ai/api/v1`, choose a `Chatbot:Model` id from OpenRouter’s model list, and set optional headers:

- `Chatbot:OpenRouterSiteUrl` — sent as `HTTP-Referer` (any valid URL you control is fine).
- `Chatbot:OpenRouterAppTitle` — sent as `X-Title` and `X-OpenRouter-Title`. If omitted, the host application name is used when non-empty.

## Identity and “who are you”

Set optional display names so answers stay accurate without editing code:

- `Chatbot:AssistantDisplayName` — shown in the Chat UI and in prompts.
- `Chatbot:ApplicationDisplayName` — product name for self-description.
- `Chatbot:TechStackDescription` — short stack summary for “how are you built” questions.
- `Chatbot:AdditionalSystemInstructions` — extra rules appended to the system prompt.

When `Provider` is `openai`, `groq`, or `ollama`, general and meta questions are answered by the configured model using a system prompt built from your live budget data and these settings. `local` uses rule-based replies only.

Optional: set `Chatbot:UseHardcodedMetaReplies` to `false` if you run without an LLM and do not want the fixed paragraphs for meta questions (“who are you”)—answers will fall through to generic local rules instead. With a working LLM, meta questions already go to the model; this flag only affects the **local fallback** paths.
