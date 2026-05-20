using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using StudentBudgetSystem.Models;
using StudentBudgetSystem.Services;

namespace StudentBudgetSystem.Controllers
{
    [Authorize]
    public class ProfileController : Controller
    {
        private readonly IUserProfileService _profileService;
        private readonly UserManager<IdentityUser> _userManager;

        public ProfileController(
            IUserProfileService profileService,
            UserManager<IdentityUser> userManager)
        {
            _profileService = profileService;
            _userManager = userManager;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var user = await _userManager.GetUserAsync(User);
            var profile = await _profileService.GetOrCreateProfileAsync(
                user?.Id,
                user?.Email ?? user?.UserName);

            return View(profile);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Index([Bind("Id,DisplayName,CurrencySymbol")] UserProfile model)
        {
            var user = await _userManager.GetUserAsync(User);
            var profile = await _profileService.GetOrCreateProfileAsync(
                user?.Id,
                user?.Email ?? user?.UserName);

            if (string.IsNullOrWhiteSpace(model.DisplayName))
                ModelState.AddModelError(nameof(UserProfile.DisplayName), "Display name is required.");

            if (string.IsNullOrWhiteSpace(model.CurrencySymbol))
                ModelState.AddModelError(nameof(UserProfile.CurrencySymbol), "Currency symbol is required.");

            if (!ModelState.IsValid)
                return View(profile);

            profile.DisplayName = model.DisplayName.Trim();
            profile.CurrencySymbol = model.CurrencySymbol.Trim();

            var initials = profile.DisplayName.Length >= 2
                ? profile.DisplayName[..2].ToUpperInvariant()
                : profile.DisplayName.ToUpperInvariant();
            profile.AvatarInitials = initials;

            await _profileService.SaveProfileAsync(profile);
            TempData["ProfileSaved"] = true;
            return RedirectToAction(nameof(Index));
        }
    }
}
