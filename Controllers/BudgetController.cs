using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StudentBudgetSystem.Data;
using StudentBudgetSystem.Models;

namespace StudentBudgetSystem.Controllers
{
    [Authorize]
    public class BudgetController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<IdentityUser> _userManager;

        public BudgetController(
            ApplicationDbContext context,
            UserManager<IdentityUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // GET
        public async Task<IActionResult> Index()
        {
            var userId = _userManager.GetUserId(User);

            var budget = await _context.Budgets
                .FirstOrDefaultAsync(b => b.UserId == userId);

            return View(budget);
        }

        // POST
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Save(decimal monthlyLimit)
        {
            var userId = _userManager.GetUserId(User);

            var existingBudget = await _context.Budgets
                .FirstOrDefaultAsync(b => b.UserId == userId);

            if (existingBudget == null)
            {
                var budget = new Budget
                {
                    MonthlyLimit = monthlyLimit,
                    UserId = userId
                };

                _context.Budgets.Add(budget);
            }
            else
            {
                existingBudget.MonthlyLimit = monthlyLimit;
            }

            await _context.SaveChangesAsync();

            return RedirectToAction("Index", "Dashboard");
        }
    }
}