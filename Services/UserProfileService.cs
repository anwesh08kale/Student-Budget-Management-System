using Microsoft.EntityFrameworkCore;
using StudentBudgetSystem.Data;
using StudentBudgetSystem.Models;

namespace StudentBudgetSystem.Services
{
    public class UserProfileService : IUserProfileService
    {
        private readonly ApplicationDbContext _context;

        public UserProfileService(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<UserProfile?> GetProfileAsync(string? userId)
        {
            if (string.IsNullOrEmpty(userId))
                return null;

            return await _context.UserProfiles
                .FirstOrDefaultAsync(p => p.UserId == userId);
        }

        public async Task<string> GetCurrencySymbolAsync(string? userId)
        {
            var profile = await GetProfileAsync(userId);
            return profile?.CurrencySymbol ?? "₹";
        }

        public async Task<string> GetDisplayNameAsync(string? userId, string? fallbackEmail)
        {
            var profile = await GetProfileAsync(userId);
            if (profile != null && !string.IsNullOrWhiteSpace(profile.DisplayName))
                return profile.DisplayName;
            return fallbackEmail ?? "User";
        }

        public async Task<UserProfile> GetOrCreateProfileAsync(string? userId, string? fallbackEmail)
        {
            var profile = await GetProfileAsync(userId);
            if (profile != null)
                return profile;

            var displayName = fallbackEmail?.Split('@')[0] ?? "User";
            var initials = displayName.Length >= 2
                ? displayName[..2].ToUpperInvariant()
                : displayName.ToUpperInvariant();

            profile = new UserProfile
            {
                UserId = userId,
                DisplayName = displayName,
                CurrencySymbol = "₹",
                AvatarInitials = initials
            };

            _context.UserProfiles.Add(profile);
            await _context.SaveChangesAsync();
            return profile;
        }

        public async Task SaveProfileAsync(UserProfile profile)
        {
            _context.UserProfiles.Update(profile);
            await _context.SaveChangesAsync();
        }
    }
}
