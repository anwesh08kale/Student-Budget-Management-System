namespace StudentBudgetSystem.Models
{
    public class ChatbotOptions
    {
        public const string SectionName = "Chatbot";

        /// <summary>"groq", "openai", "ollama", or "local"</summary>
        public string Provider { get; set; } = "groq";

        public string ApiKey { get; set; } = string.Empty;

        public string Model { get; set; } = "llama3-8b-8192";

        public string BaseUrl { get; set; } = "https://api.groq.com/openai/v1";

        /// <summary>Shown in UI and prompts. If empty, the host application name is used.</summary>
        public string AssistantDisplayName { get; set; } = string.Empty;

        /// <summary>Product name for identity prompts. If empty, the host application name is used.</summary>
        public string ApplicationDisplayName { get; set; } = string.Empty;

        /// <summary>Optional description of the app stack for "how are you built" style questions.</summary>
        public string TechStackDescription { get; set; } = string.Empty;

        /// <summary>Optional extra system instructions appended to the built-in prompt.</summary>
        public string AdditionalSystemInstructions { get; set; } = string.Empty;

        /// <summary>OpenRouter optional header HTTP-Referer (site URL).</summary>
        public string OpenRouterSiteUrl { get; set; } = string.Empty;

        /// <summary>OpenRouter optional header X-Title.</summary>
        public string OpenRouterAppTitle { get; set; } = string.Empty;

        public int MaxTokens { get; set; } = 1024;

        public double Temperature { get; set; } = 0.5;

        /// <summary>
        /// When true (default), Provider "local" or missing LLM credentials use fixed short replies for meta questions ("who are you", etc.).
        /// When false, those flows skip canned meta and rely on keyword budgets rules + generic fallback.
        /// When an LLM is configured successfully, meta questions always go to the model (dynamic); this flag does not apply.
        /// </summary>
        public bool UseHardcodedMetaReplies { get; set; } = true;
    }
}
