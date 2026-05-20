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
    public class CategoryBudgetController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<IdentityUser> _userManager;
        private readonly IUserProfileService _profileService;

        public CategoryBudgetController(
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
            var now = DateTime.Now;

            var limits = await _context.CategoryBudgets
                .Where(c => c.UserId == userId)
                .OrderBy(c => c.Category)
                .ToListAsync();

            var monthSpending = await _context.Expenses
                .Where(e => e.UserId == userId
                         && e.Date.Month == now.Month
                         && e.Date.Year == now.Year)
                .GroupBy(e => e.Category)
                .Select(g => new { Category = g.Key, Total = g.Sum(e => e.Amount) })
                .ToDictionaryAsync(x => x.Category, x => x.Total);

            var rows = limits.Select(l => new CategoryBudgetRow
            {
                Id = l.Id,
                Category = l.Category,
                MonthlyLimit = l.MonthlyLimit,
                CurrentMonthSpent = monthSpending.GetValueOrDefault(l.Category, 0)
            }).ToList();

            var vm = new CategoryBudgetIndexViewModel
            {
                Rows = rows,
                CurrencySymbol = await _profileService.GetCurrencySymbolAsync(userId)
            };

            return View(vm);
        }

        public async Task<IActionResult> Create()
        {
            ViewBag.ExistingCategories = await GetCategorySelectListAsync();
            return View(new CategoryBudget());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("Category,MonthlyLimit")] CategoryBudget categoryBudget)
        {
            var userId = _userManager.GetUserId(User);
            var duplicate = await _context.CategoryBudgets
                .AnyAsync(c => c.UserId == userId && c.Category == categoryBudget.Category);

            if (duplicate)
                ModelState.AddModelError(nameof(CategoryBudget.Category), "A limit for this category already exists.");

            if (ModelState.IsValid)
            {
                categoryBudget.UserId = userId;
                _context.CategoryBudgets.Add(categoryBudget);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }

            ViewBag.ExistingCategories = await GetCategorySelectListAsync();
            return View(categoryBudget);
        }

        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
                return NotFound();

            var userId = _userManager.GetUserId(User);
            var item = await _context.CategoryBudgets
                .FirstOrDefaultAsync(c => c.Id == id && c.UserId == userId);
            if (item == null)
                return NotFound();

            return View(item);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("Id,Category,MonthlyLimit")] CategoryBudget categoryBudget)
        {
            if (id != categoryBudget.Id)
                return NotFound();

            var userId = _userManager.GetUserId(User);
            var existing = await _context.CategoryBudgets
                .FirstOrDefaultAsync(c => c.Id == id && c.UserId == userId);
            if (existing == null)
                return NotFound();

            var duplicate = await _context.CategoryBudgets
                .AnyAsync(c => c.UserId == userId
                          && c.Category == categoryBudget.Category
                          && c.Id != id);

            if (duplicate)
                ModelState.AddModelError(nameof(CategoryBudget.Category), "A limit for this category already exists.");

            if (ModelState.IsValid)
            {
                existing.Category = categoryBudget.Category;
                existing.MonthlyLimit = categoryBudget.MonthlyLimit;
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }

            return View(categoryBudget);
        }

        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
                return NotFound();

            var userId = _userManager.GetUserId(User);
            var item = await _context.CategoryBudgets
                .FirstOrDefaultAsync(c => c.Id == id && c.UserId == userId);
            if (item == null)
                return NotFound();

            return View(item);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var userId = _userManager.GetUserId(User);
            var item = await _context.CategoryBudgets
                .FirstOrDefaultAsync(c => c.Id == id && c.UserId == userId);

            if (item != null)
            {
                _context.CategoryBudgets.Remove(item);
                await _context.SaveChangesAsync();
            }

            return RedirectToAction(nameof(Index));
        }

        private async Task<List<string>> GetCategorySelectListAsync()
        {
            var userId = _userManager.GetUserId(User);
            return await _context.Expenses
                .Where(e => e.UserId == userId)
                .Select(e => e.Category)
                .Distinct()
                .OrderBy(c => c)
                .ToListAsync();
        }
    }
}
