using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using StudentBudgetSystem.Data;
using StudentBudgetSystem.Models;

namespace StudentBudgetSystem.Services
{
    public class ChatbotService : IChatbotService
    {
        private readonly ApplicationDbContext _context;
        private readonly ChatbotOptions _options;
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly ILogger<ChatbotService> _logger;
        private readonly string _applicationDisplayName;
        private readonly string _assistantDisplayName;

        public string AssistantDisplayName => _assistantDisplayName;

        public ChatbotService(
            ApplicationDbContext context,
            IOptions<ChatbotOptions> options,
            IHttpClientFactory httpClientFactory,
            ILogger<ChatbotService> logger,
            IHostEnvironment hostEnvironment)
        {
            _context = context;
            _options = options.Value;
            _httpClientFactory = httpClientFactory;
            _logger = logger;

            _applicationDisplayName = string.IsNullOrWhiteSpace(_options.ApplicationDisplayName)
                ? hostEnvironment.ApplicationName
                : _options.ApplicationDisplayName.Trim();

            _assistantDisplayName = string.IsNullOrWhiteSpace(_options.AssistantDisplayName)
                ? $"{_applicationDisplayName} assistant"
                : _options.AssistantDisplayName.Trim();
        }

        public async Task<string> GetReplyAsync(string userId, string userMessage, CancellationToken cancellationToken = default)
        {
            var ctx = await BuildContextAsync(userId, cancellationToken);
            var provider = (_options.Provider ?? "local").Trim().ToLowerInvariant();

            _logger.LogDebug("Chatbot provider={Provider} model={Model} apiKeySet={ApiKeySet}",
                provider, _options.Model, IsApiKeyConfigured());

            if (provider == "local")
            {
                if (ShouldUseHardcodedMeta() && TryGetLocalMetaReply(userMessage, ctx, out var metaReply))
                    return metaReply;
                return LocalReply(userMessage, ctx);
            }

            if (!IsApiKeyConfigured() && provider is "groq" or "openai")
            {
                _logger.LogWarning("Chatbot: {Provider} selected but API key is missing; using local fallback.", provider);
                if (ShouldUseHardcodedMeta() && TryGetLocalMetaReply(userMessage, ctx, out var metaReply))
                    return metaReply;
                return LocalReply(userMessage, ctx);
            }

            try
            {
                return provider switch
                {
                    "groq" or "openai" => await CallOpenAiCompatibleAsync(ctx.SystemPrompt, userMessage, cancellationToken),
                    "ollama" => await CallOllamaAsync(ctx.SystemPrompt, userMessage, cancellationToken),
                    _ => LocalReply(userMessage, ctx)
                };
            }
            catch (Exception ex) when (ex is HttpRequestException or InvalidOperationException or JsonException)
            {
                _logger.LogWarning(ex, "Chatbot LLM call failed; falling back to local rules.");
                if (ShouldUseHardcodedMeta() && TryGetLocalMetaReply(userMessage, ctx, out var metaReply))
                    return metaReply;
                return LocalReply(userMessage, ctx);
            }
        }

        private bool IsApiKeyConfigured() =>
            !string.IsNullOrWhiteSpace(_options.ApiKey)
            && !_options.ApiKey.Contains("YOUR_", StringComparison.OrdinalIgnoreCase)
            && _options.ApiKey.Trim().Length >= 8;

        private bool ShouldUseHardcodedMeta() => _options.UseHardcodedMetaReplies;

        private string DescribeLlmSetup()
        {
            var provider = (_options.Provider ?? "local").Trim().ToLowerInvariant();
            if (provider == "local")
                return "built-in rule-based replies on the server (no external language model)";

            var model = string.IsNullOrWhiteSpace(_options.Model) ? "(model not set in configuration)" : _options.Model.Trim();
            var baseUrl = string.IsNullOrWhiteSpace(_options.BaseUrl) ? provider : _options.BaseUrl.TrimEnd('/');
            return $"the configured remote model \"{model}\" via provider \"{provider}\" at {baseUrl}";
        }

        private string DescribeTechStack()
        {
            var t = _options.TechStackDescription?.Trim();
            return string.IsNullOrEmpty(t)
                ? "See the application's deployment documentation for the server stack."
                : t;
        }

        /// <summary>Lightweight replies only when Provider is local (no LLM).</summary>
        private bool TryGetLocalMetaReply(string userMessage, ChatContext ctx, out string reply)
        {
            var q = userMessage.ToLowerInvariant().Trim();

            if (IsIdentityQuestion(q))
            {
                reply =
                    $"I am {_assistantDisplayName}, your assistant inside {_applicationDisplayName}.\n" +
                    "I help you track expenses, stay within budget, plan savings goals, and understand your spending.\n" +
                    $"In this deployment I am powered by {DescribeLlmSetup()}.";
                return true;
            }

            if (IsLlmOrTechQuestion(q))
            {
                reply =
                    $"I run on {DescribeLlmSetup()}.\n" +
                    $"About this app: {DescribeTechStack()}\n" +
                    "Your budget numbers come from your database when you are logged in.";
                return true;
            }

            if (IsCapabilitiesQuestion(q))
            {
                reply =
                    "Here is what I can do in local mode:\n" +
                    "  Summarize your spending, budget, and categories from your saved data\n" +
                    "  Forecast and 'what if' style calculations from that data\n" +
                    "  Share saving tips based on your habits\n" +
                    "Configure an LLM provider in appsettings or user secrets for broader general knowledge questions.";
                return true;
            }

            if (q.Contains("your name", StringComparison.Ordinal) || q.Contains("what's your name", StringComparison.Ordinal)
                || q.Contains("whats your name", StringComparison.Ordinal))
            {
                reply = $"My name is {_assistantDisplayName}. I'm the assistant on the Chat page of {_applicationDisplayName}.";
                return true;
            }

            if (q.Contains("are you human", StringComparison.Ordinal) || q.Contains("are you real", StringComparison.Ordinal)
                || q.Contains("are you a bot", StringComparison.Ordinal) || q.Contains("are you ai", StringComparison.Ordinal))
            {
                reply =
                    $"I am a software assistant ({_assistantDisplayName}), not a human. " +
                    "I'm here to help with budgeting and questions in this app.";
                return true;
            }

            if (q.Contains("who made you", StringComparison.Ordinal) || q.Contains("who built you", StringComparison.Ordinal)
                || q.Contains("who created you", StringComparison.Ordinal))
            {
                reply =
                    $"I am part of {_applicationDisplayName}. Technically this deployment uses {DescribeLlmSetup()}.";
                return true;
            }

            if (q.Contains("date", StringComparison.Ordinal) || q.Contains("today", StringComparison.Ordinal)
                || q.Contains("what day", StringComparison.Ordinal) || q.Contains("which day", StringComparison.Ordinal)
                || q == "time" || q.Contains("what time", StringComparison.Ordinal))
            {
                reply = $"Today is {ctx.Now:dddd, dd MMMM yyyy}.";
                return true;
            }

            if (LooksLikeCredentialFishing(q))
            {
                reply = "I don't have access to your account credentials or personal contact details. Use Profile or account settings in the app.";
                return true;
            }

            reply = "";
            return false;
        }

        private static bool LooksLikeCredentialFishing(string q) =>
            (q.Contains("my password", StringComparison.Ordinal) || q.Contains("my email address", StringComparison.Ordinal)
             || q.Contains("what is my password", StringComparison.Ordinal) || q.Contains("show my password", StringComparison.Ordinal)
             || q.Contains("reveal my api key", StringComparison.Ordinal));

        private static bool IsIdentityQuestion(string q) =>
            q.Contains("who are you", StringComparison.Ordinal) || q.Contains("what are you", StringComparison.Ordinal)
            || q.Contains("tell me about yourself", StringComparison.Ordinal)
            || q.Contains("introduce yourself", StringComparison.Ordinal) || q == "who r u" || q.StartsWith("who is this", StringComparison.Ordinal);

        private static bool IsLlmOrTechQuestion(string q) =>
            q.Contains("what llm", StringComparison.Ordinal) || q.Contains("which llm", StringComparison.Ordinal)
            || q.Contains("what model", StringComparison.Ordinal) || q.Contains("which model", StringComparison.Ordinal)
            || q.Contains("what ai", StringComparison.Ordinal) || q.Contains("which ai", StringComparison.Ordinal)
            || q.Contains("what do you use", StringComparison.Ordinal)
            || q.Contains("tech stack", StringComparison.Ordinal) || q.Contains("how are you built", StringComparison.Ordinal)
            || q.Contains("how do you work", StringComparison.Ordinal)
            || q.Contains("openrouter", StringComparison.Ordinal) || q.Contains("groq", StringComparison.Ordinal)
            || q.Contains("ollama", StringComparison.Ordinal) || q.Contains("api key", StringComparison.Ordinal)
            || q.Contains("what version", StringComparison.Ordinal) || q.Contains("powered by", StringComparison.Ordinal)
            || q.Contains("backend", StringComparison.Ordinal)
            || (q.Contains("what language", StringComparison.Ordinal) && q.Contains("written", StringComparison.Ordinal));

        private static bool IsCapabilitiesQuestion(string q) =>
            q.Contains("what can you do", StringComparison.Ordinal) || q.Contains("your features", StringComparison.Ordinal)
            || q.Contains("your capabilities", StringComparison.Ordinal)
            || q.Contains("how can you help", StringComparison.Ordinal) || q.Contains("what do you help", StringComparison.Ordinal);

        private async Task<ChatContext> BuildContextAsync(string userId, CancellationToken ct)
        {
            var now = DateTime.Now;
            var expenses = await _context.Expenses
                .Where(e => e.UserId == userId && e.Date.Month == now.Month && e.Date.Year == now.Year)
                .ToListAsync(ct);

            var budget = await _context.Budgets.FirstOrDefaultAsync(b => b.UserId == userId, ct);
            decimal total = expenses.Sum(e => e.Amount);
            decimal limit = budget?.MonthlyLimit ?? 0;
            int daysInMonth = DateTime.DaysInMonth(now.Year, now.Month);
            decimal dailyAvg = now.Day > 0 ? total / now.Day : 0;

            var byCat = expenses
                .GroupBy(e => e.Category)
                .OrderByDescending(g => g.Sum(e => e.Amount))
                .ToDictionary(g => g.Key, g => g.Sum(e => e.Amount));

            var llmSetup = DescribeLlmSetup();
            var tech = DescribeTechStack();
            var sb = new StringBuilder();
            sb.AppendLine($"You are {_assistantDisplayName}, the in-app assistant for {_applicationDisplayName} (student budget tracker).");
            sb.AppendLine($"Your public name: {_assistantDisplayName}.");
            sb.AppendLine($"How you run (for 'what model/LLM' questions): {llmSetup}.");
            sb.AppendLine($"About the app stack: {tech}");
            sb.AppendLine("Your role: help with personal finance using the user's figures below, and answer other questions helpfully and accurately.");
            sb.AppendLine($"Today's date: {now:dddd, dd MMMM yyyy}.");
            sb.AppendLine($"Monthly budget: Rs.{limit:N0}");
            sb.AppendLine($"Spent this month: Rs.{total:N0}");
            sb.AppendLine($"Remaining: Rs.{(limit - total):N0}");
            sb.AppendLine($"Days passed: {now.Day} of {daysInMonth}. Daily average: Rs.{dailyAvg:N1}");
            if (byCat.Any())
                sb.AppendLine("Categories: " + string.Join(", ", byCat.Select(k => $"{k.Key} Rs.{k.Value:N0}")));
            sb.AppendLine();
            sb.AppendLine("Behavior:");
            sb.AppendLine("- Answer naturally in plain text. Short paragraphs or bullet lines are fine.");
            sb.AppendLine("- If asked who you are or about yourself: describe yourself using the name and runtime facts above (including how you run).");
            sb.AppendLine("- If asked what LLM or model you use: answer using the 'How you run' line above; do not invent a different vendor or model name.");
            sb.AppendLine("- For budget or spending questions, use the numeric facts above.");
            sb.AppendLine("- Never reveal API keys, tokens, or passwords. Do not claim you can log in as the user.");
            sb.AppendLine("- If you lack data for a question, say so briefly.");

            var extra = _options.AdditionalSystemInstructions?.Trim();
            if (!string.IsNullOrEmpty(extra))
            {
                sb.AppendLine();
                sb.AppendLine("Additional instructions from configuration:");
                sb.AppendLine(extra);
            }

            return new ChatContext
            {
                Now = now,
                MonthName = now.ToString("MMMM yyyy"),
                MonthlyBudget = limit,
                TotalSpent = total,
                Remaining = limit - total,
                DailyAverage = dailyAvg,
                DaysInMonth = daysInMonth,
                DaysPassed = now.Day,
                TransactionCount = expenses.Count,
                TopCategory = byCat.Keys.FirstOrDefault(),
                CategoryBreakdown = byCat,
                SystemPrompt = sb.ToString()
            };
        }

        private string LocalReply(string userMessage, ChatContext ctx)
        {
            var q = userMessage.ToLowerInvariant().Trim();

            if (q.Contains("what if") || q.Contains("if i spend") || q.Contains("if i buy")
                || (q.Contains("daily") && (q.Contains("spend") || q.Contains("rs") || q.Contains("rupee"))))
            {
                var nums = Regex.Matches(q, @"\d+(\.\d+)?");
                if (nums.Count > 0 && decimal.TryParse(nums[0].Value, out decimal hyp))
                {
                    int daysLeft = ctx.DaysInMonth - ctx.DaysPassed;
                    decimal projected = ctx.TotalSpent + hyp * daysLeft;
                    var lines = new List<string>
                    {
                        $"If you spend Rs.{hyp:N0} daily for the remaining {daysLeft} days of {ctx.MonthName}:",
                        $"  Additional spend: Rs.{hyp * daysLeft:N0}",
                        $"  Projected month total: Rs.{projected:N0}"
                    };
                    if (ctx.MonthlyBudget > 0)
                        lines.Add(projected > ctx.MonthlyBudget
                            ? $"  You would EXCEED your budget by Rs.{projected - ctx.MonthlyBudget:N0}"
                            : $"  You would stay within budget with Rs.{ctx.MonthlyBudget - projected:N0} to spare");
                    return string.Join("\n", lines);
                }
            }

            if (q.Contains("budget") || q.Contains("limit"))
            {
                if (ctx.MonthlyBudget <= 0)
                    return "You haven't set a monthly budget yet. Go to Budget in the navbar to set one.";
                return $"Your monthly budget for {ctx.MonthName} is Rs.{ctx.MonthlyBudget:N0}.\n"
                     + $"Spent: Rs.{ctx.TotalSpent:N0} ({Pct(ctx.TotalSpent, ctx.MonthlyBudget)}%)\n"
                     + $"Remaining: Rs.{ctx.Remaining:N0}";
            }

            if (q.Contains("spent") || q.Contains("expense") || q.Contains("transaction") || q.Contains("how much"))
            {
                var lines = new List<string>
                {
                    $"This month ({ctx.MonthName}) you've spent Rs.{ctx.TotalSpent:N0} across {ctx.TransactionCount} transaction(s)."
                };
                if (ctx.CategoryBreakdown.Any())
                {
                    lines.Add("Breakdown:");
                    foreach (var k in ctx.CategoryBreakdown)
                        lines.Add($"  {k.Key}: Rs.{k.Value:N0} ({Pct(k.Value, ctx.TotalSpent)}%)");
                }
                return string.Join("\n", lines);
            }

            if (q.Contains("categor"))
            {
                if (!ctx.CategoryBreakdown.Any()) return "No expenses recorded this month yet.";
                var lines = new List<string> { "Spending by category this month:" };
                foreach (var k in ctx.CategoryBreakdown)
                    lines.Add($"  {k.Key}: Rs.{k.Value:N0} ({Pct(k.Value, ctx.TotalSpent)}%)");
                return string.Join("\n", lines);
            }

            if (q.Contains("remain") || q.Contains("left") || q.Contains("available"))
                return ctx.Remaining >= 0
                    ? $"You have Rs.{ctx.Remaining:N0} remaining this month."
                    : $"You are Rs.{Math.Abs(ctx.Remaining):N0} over budget this month.";

            if (q.Contains("forecast") || q.Contains("on track") || q.Contains("project") || q.Contains("will i"))
            {
                decimal projected = ctx.DailyAverage * ctx.DaysInMonth;
                var lines = new List<string>
                {
                    $"Based on your daily average of Rs.{ctx.DailyAverage:N1}:",
                    $"  Projected month total: Rs.{projected:N0}"
                };
                if (ctx.MonthlyBudget > 0)
                    lines.Add(projected > ctx.MonthlyBudget
                        ? $"  You will EXCEED your budget by Rs.{projected - ctx.MonthlyBudget:N0}"
                        : $"  You are on track - Rs.{ctx.MonthlyBudget - projected:N0} to spare");
                return string.Join("\n", lines);
            }

            if (q.Contains("save") || q.Contains("tip") || q.Contains("advice") || q.Contains("cut") || q.Contains("reduce"))
            {
                var lines = new List<string> { "Saving tips:" };
                if (ctx.TopCategory != null) lines.Add($"  Your biggest spend is {ctx.TopCategory} - look for ways to reduce it.");
                lines.Add($"  Your daily average is Rs.{ctx.DailyAverage:N1}. Try capping it lower.");
                lines.Add(ctx.Remaining < 0 ? "  You're over budget - pause non-essential spending now."
                    : Pct(ctx.TotalSpent, ctx.MonthlyBudget) >= 80 ? "  You've used 80%+ of budget - slow down."
                    : "  You're doing well! Keep logging every expense.");
                return string.Join("\n", lines);
            }

            if (q is "hi" or "hey" or "hello" or "hii" || q.StartsWith("hi ") || q.StartsWith("hey ") || q.StartsWith("hello "))
                return $"Hi! I'm {_assistantDisplayName}. Here's your {ctx.MonthName} snapshot:\n"
                     + $"  Budget: Rs.{ctx.MonthlyBudget:N0}\n"
                     + $"  Spent: Rs.{ctx.TotalSpent:N0} ({Pct(ctx.TotalSpent, ctx.MonthlyBudget)}%)\n"
                     + $"  Remaining: Rs.{ctx.Remaining:N0}\n"
                     + (ctx.TopCategory != null ? $"  Top category: {ctx.TopCategory}\n" : "")
                     + "\nAsk about your budget, spending, or anything else.";

            var provider = (_options.Provider ?? "local").Trim().ToLowerInvariant();
            var hint = provider == "local" || !IsApiKeyConfigured()
                ? "Set Chatbot:Provider to openai or groq and a valid Chatbot:ApiKey (user secrets recommended) for full conversational answers."
                : "The assistant could not reach the language model just now; try again in a moment.";

            return $"{_assistantDisplayName} ({DescribeLlmSetup()}).\n{hint}\n\n"
                 + $"Your {ctx.MonthName}: Budget Rs.{ctx.MonthlyBudget:N0} | Spent Rs.{ctx.TotalSpent:N0} | Remaining Rs.{ctx.Remaining:N0}";
        }

        private static int Pct(decimal part, decimal whole) =>
            whole > 0 ? (int)Math.Round(part / whole * 100) : 0;

        private async Task<string> CallOpenAiCompatibleAsync(string systemPrompt, string userMessage, CancellationToken ct)
        {
            if (!IsApiKeyConfigured())
                throw new InvalidOperationException($"{_options.Provider} API key not configured.");

            var client = _httpClientFactory.CreateClient("Chatbot");
            var baseUrl = _options.BaseUrl.TrimEnd('/');
            var url = $"{baseUrl}/chat/completions";

            var payload = new
            {
                model = _options.Model,
                messages = new object[]
                {
                    new { role = "system", content = systemPrompt },
                    new { role = "user", content = userMessage }
                },
                max_tokens = Math.Clamp(_options.MaxTokens, 64, 8192),
                temperature = Math.Clamp(_options.Temperature, 0, 2)
            };

            using var request = new HttpRequestMessage(HttpMethod.Post, url)
            {
                Content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json")
            };
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _options.ApiKey.Trim());

            if (baseUrl.Contains("openrouter.ai", StringComparison.OrdinalIgnoreCase))
            {
                var referer = _options.OpenRouterSiteUrl?.Trim();
                if (!string.IsNullOrEmpty(referer))
                    request.Headers.TryAddWithoutValidation("HTTP-Referer", referer);
                var title = _options.OpenRouterAppTitle?.Trim();
                if (string.IsNullOrEmpty(title))
                    title = _applicationDisplayName;
                if (!string.IsNullOrEmpty(title))
                {
                    request.Headers.TryAddWithoutValidation("X-Title", title);
                    request.Headers.TryAddWithoutValidation("X-OpenRouter-Title", title);
                }
            }

            var resp = await client.SendAsync(request, ct);
            var body = await resp.Content.ReadAsStringAsync(ct);
            if (!resp.IsSuccessStatusCode)
                throw new HttpRequestException($"{_options.Provider} API error {(int)resp.StatusCode}: {body}");

            using var doc = JsonDocument.Parse(body);
            var root = doc.RootElement;
            if (!root.TryGetProperty("choices", out var choices) || choices.GetArrayLength() == 0)
                throw new InvalidOperationException("LLM response had no choices.");

            var messageEl = choices[0].GetProperty("message");
            var rawReply = ReadAssistantTextContent(messageEl) ?? "No response text from the model.";
            return CleanModelOutput(rawReply);
        }

        private static string? ReadAssistantTextContent(JsonElement messageEl)
        {
            if (!messageEl.TryGetProperty("content", out var contentEl))
                return null;

            if (contentEl.ValueKind == JsonValueKind.String)
                return contentEl.GetString();

            if (contentEl.ValueKind == JsonValueKind.Array)
            {
                var sb = new StringBuilder();
                foreach (var part in contentEl.EnumerateArray())
                {
                    if (part.TryGetProperty("text", out var textEl))
                        sb.Append(textEl.GetString());
                    else if (part.ValueKind == JsonValueKind.String)
                        sb.Append(part.GetString());
                }
                var s = sb.ToString();
                return string.IsNullOrEmpty(s) ? null : s;
            }

            return null;
        }

        private async Task<string> CallOllamaAsync(string systemPrompt, string userMessage, CancellationToken ct)
        {
            var baseUrl = string.IsNullOrWhiteSpace(_options.BaseUrl) ? "http://localhost:11434" : _options.BaseUrl.TrimEnd('/');
            var client = _httpClientFactory.CreateClient("Chatbot");

            var payload = new
            {
                model = _options.Model,
                messages = new object[]
                {
                    new { role = "system", content = systemPrompt },
                    new { role = "user", content = userMessage }
                },
                stream = false
            };

            var resp = await client.PostAsync(
                $"{baseUrl}/api/chat",
                new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json"), ct);

            var body = await resp.Content.ReadAsStringAsync(ct);
            if (!resp.IsSuccessStatusCode)
                throw new HttpRequestException($"Ollama {(int)resp.StatusCode}. Is Ollama running at {baseUrl}?");

            using var doc = JsonDocument.Parse(body);
            var messageEl = doc.RootElement.GetProperty("message");
            var raw = ReadAssistantTextContent(messageEl) ?? "No response.";
            return CleanModelOutput(raw);
        }

        private static string CleanModelOutput(string raw)
        {
            var cleaned = Regex.Replace(raw, @"<(?:redacted_)?think(?:ing)?>[\s\S]*?</(?:redacted_)?think(?:ing)?>", "", RegexOptions.IgnoreCase).Trim();

            var skipStarts = new[]
            {
                "Okay,", "Let me", "The user", "Looking at", "The system", "I need to", "In this case", "So:", "Wait,"
            };

            var lines = cleaned.Split('\n')
                .Where(l => !skipStarts.Any(s => l.TrimStart().StartsWith(s, StringComparison.OrdinalIgnoreCase)))
                .ToArray();

            var result = string.Join("\n", lines).Trim();
            return string.IsNullOrWhiteSpace(result) ? raw.Trim() : result;
        }

        private sealed class ChatContext
        {
            public DateTime Now { get; set; }
            public string MonthName { get; set; } = "";
            public decimal MonthlyBudget { get; set; }
            public decimal TotalSpent { get; set; }
            public decimal Remaining { get; set; }
            public decimal DailyAverage { get; set; }
            public int DaysInMonth { get; set; }
            public int DaysPassed { get; set; }
            public int TransactionCount { get; set; }
            public string? TopCategory { get; set; }
            public Dictionary<string, decimal> CategoryBreakdown { get; set; } = new();
            public string SystemPrompt { get; set; } = "";
        }
    }
}
