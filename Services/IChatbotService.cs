namespace StudentBudgetSystem.Services
{
    public interface IChatbotService
    {
        /// <summary>Resolved assistant label for UI (from configuration or host application name).</summary>
        string AssistantDisplayName { get; }

        Task<string> GetReplyAsync(string userId, string userMessage, CancellationToken cancellationToken = default);
    }
}
