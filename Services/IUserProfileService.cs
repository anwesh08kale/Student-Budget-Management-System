using StudentBudgetSystem.Models;

namespace StudentBudgetSystem.Services
{
    public interface IUserProfileService
    {
        Task<UserProfile?> GetProfileAsync(string? userId);
        Task<string> GetCurrencySymbolAsync(string? userId);
        Task<string> GetDisplayNameAsync(string? userId, string? fallbackEmail);
        Task<UserProfile> GetOrCreateProfileAsync(string? userId, string? fallbackEmail);
        Task SaveProfileAsync(UserProfile profile);
    }
}
