using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StudentBudgetSystem.Data;
using StudentBudgetSystem.Models;
using StudentBudgetSystem.Services;

namespace StudentBudgetSystem.Controllers
{
    [Authorize]
    public class SavingsGoalsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<IdentityUser> _userManager;
        private readonly IUserProfileService _profileService;

        public SavingsGoalsController(
            ApplicationDbContext context,
            UserManager<IdentityUser> userManager,
            IUserProfileService profileService)
        {
            _context = context;
            _userManager = userManager;
            _profileService = profileService;
        }

        public async Task<IActionResult> Index()
        {
            var userId = _userManager.GetUserId(User);
            var goals = await _context.SavingsGoals
                .Where(g => g.UserId == userId)
                .OrderBy(g => g.Deadline ?? DateTime.MaxValue)
                .ToListAsync();

            var vm = new SavingsGoalsIndexViewModel
            {
                Goals = goals,
                CurrencySymbol = await _profileService.GetCurrencySymbolAsync(userId)
            };

            return View(vm);
        }

        public IActionResult Create()
        {
            return View(new SavingsGoal());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("Title,TargetAmount,SavedAmount,Deadline,Notes")] SavingsGoal goal)
        {
            if (ModelState.IsValid)
            {
                goal.UserId = _userManager.GetUserId(User);
                _context.SavingsGoals.Add(goal);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            return View(goal);
        }

        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
                return NotFound();

            var userId = _userManager.GetUserId(User);
            var goal = await _context.SavingsGoals
                .FirstOrDefaultAsync(g => g.Id == id && g.UserId == userId);
            if (goal == null)
                return NotFound();

            return View(goal);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("Id,Title,TargetAmount,SavedAmount,Deadline,Notes")] SavingsGoal goal)
        {
            if (id != goal.Id)
                return NotFound();

            var userId = _userManager.GetUserId(User);
            var existing = await _context.SavingsGoals
                .FirstOrDefaultAsync(g => g.Id == id && g.UserId == userId);
            if (existing == null)
                return NotFound();

            if (ModelState.IsValid)
            {
                existing.Title = goal.Title;
                existing.TargetAmount = goal.TargetAmount;
                existing.SavedAmount = goal.SavedAmount;
                existing.Deadline = goal.Deadline;
                existing.Notes = goal.Notes;
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }

            return View(goal);
        }

        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
                return NotFound();

            var userId = _userManager.GetUserId(User);
            var goal = await _context.SavingsGoals
                .FirstOrDefaultAsync(g => g.Id == id && g.UserId == userId);
            if (goal == null)
                return NotFound();

            return View(goal);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var userId = _userManager.GetUserId(User);
            var goal = await _context.SavingsGoals
                .FirstOrDefaultAsync(g => g.Id == id && g.UserId == userId);

            if (goal != null)
            {
                _context.SavingsGoals.Remove(goal);
                await _context.SaveChangesAsync();
            }

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddContribution(int id, decimal amount)
        {
            if (amount <= 0)
                return RedirectToAction(nameof(Index));

            var userId = _userManager.GetUserId(User);
            var goal = await _context.SavingsGoals
                .FirstOrDefaultAsync(g => g.Id == id && g.UserId == userId);

            if (goal != null)
            {
                goal.SavedAmount += amount;
                await _context.SaveChangesAsync();
            }

            return RedirectToAction(nameof(Index));
        }
    }
}
