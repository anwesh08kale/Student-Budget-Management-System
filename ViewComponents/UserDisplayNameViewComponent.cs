using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using StudentBudgetSystem.Services;

namespace StudentBudgetSystem.ViewComponents
{
    public class UserDisplayNameViewComponent : ViewComponent
    {
        private readonly IUserProfileService _profileService;
        private readonly UserManager<IdentityUser> _userManager;

        public UserDisplayNameViewComponent(
            IUserProfileService profileService,
            UserManager<IdentityUser> userManager)
        {
            _profileService = profileService;
            _userManager = userManager;
        }

        public async Task<IViewComponentResult> InvokeAsync()
        {
            var user = await _userManager.GetUserAsync(HttpContext.User);
            var displayName = await _profileService.GetDisplayNameAsync(
                user?.Id,
                user?.Email ?? user?.UserName);

            return View(model: displayName);
        }
    }
}
