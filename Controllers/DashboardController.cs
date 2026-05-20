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
    public class DashboardController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<IdentityUser> _userManager;
        private readonly IUserProfileService _profileService;

        public DashboardController(
            ApplicationDbContext context,
            UserManager<IdentityUser> userManager,
            IUserProfileService profileService)
        {
            _context = context;
            _userManager = userManager;
            _profileService = profileService;
        }

        public async Task<IActionResult> Index(int? month, int? year)
        {
            var userId = _userManager.GetUserId(User);
            var now = DateTime.Now;
            int displayMonth = month ?? now.Month;
            int displayYear  = year  ?? now.Year;

            // ── Apply any due recurring expenses first ──
            await ApplyRecurringExpensesAsync(userId!, now);

            // ── Fetch this month's expenses ──
            var expenses = await _context.Expenses
                .Where(e => e.UserId == userId
                         && e.Date.Month == displayMonth
                         && e.Date.Year  == displayYear)
                .ToListAsync();

            var totalExpenses     = expenses.Sum(e => e.Amount);
            var totalTransactions = expenses.Count;
            var highestExpense    = expenses.Any() ? expenses.Max(e => e.Amount) : 0;
            var topCategory       = expenses
                .GroupBy(e => e.Category)
                .OrderByDescending(g => g.Sum(e => e.Amount))
                .Select(g => g.Key)
                .FirstOrDefault();
            var recentExpenses    = expenses.OrderByDescending(e => e.Date).Take(5).ToList();
            var categoryExpenses  = expenses
                .GroupBy(e => e.Category)
                .ToDictionary(g => g.Key, g => g.Sum(e => e.Amount));

            // ── Budget ──
            var budget       = await _context.Budgets.FirstOrDefaultAsync(b => b.UserId == userId);
            decimal monthly  = budget?.MonthlyLimit ?? 0;
            decimal remaining = monthly - totalExpenses;
            decimal pct       = monthly > 0 ? (totalExpenses / monthly) * 100 : 0;

            // ── Alert level ──
            int alertLevel = 0;
            if (pct >= 100) alertLevel = 2;
            else if (pct >= 80) alertLevel = 1;

            // ── Spending forecast (only meaningful for current month) ──
            int daysInMonth  = DateTime.DaysInMonth(displayYear, displayMonth);
            int daysPassed   = (displayMonth == now.Month && displayYear == now.Year)
                               ? now.Day : daysInMonth;
            decimal dailyAvg = daysPassed > 0 ? totalExpenses / daysPassed : 0;
            decimal projected = dailyAvg * daysInMonth;
            int? forecastExceedDay = null;
            if (monthly > 0 && dailyAvg > 0 && totalExpenses < monthly)
            {
                decimal daysToExceed = (monthly - totalExpenses) / dailyAvg;
                int exceedDay = daysPassed + (int)Math.Ceiling(daysToExceed);
                if (exceedDay <= daysInMonth)
                    forecastExceedDay = exceedDay;
            }

            // ── Monthly trend (last 6 months) ──
            var trend = new List<MonthlyTrendPoint>();
            for (int i = 5; i >= 0; i--)
            {
                var d   = new DateTime(now.Year, now.Month, 1).AddMonths(-i);
                var amt = await _context.Expenses
                    .Where(e => e.UserId == userId && e.Date.Month == d.Month && e.Date.Year == d.Year)
                    .SumAsync(e => (decimal?)e.Amount) ?? 0;
                trend.Add(new MonthlyTrendPoint
                {
                    Label  = d.ToString("MMM"),
                    Amount = amt,
                    Budget = monthly
                });
            }

            var topGoals = await _context.SavingsGoals
                .Where(g => g.UserId == userId && g.SavedAmount < g.TargetAmount)
                .OrderBy(g => g.Deadline ?? DateTime.MaxValue)
                .Take(2)
                .ToListAsync();

            var categoryLimits = await _context.CategoryBudgets
                .Where(c => c.UserId == userId)
                .ToListAsync();

            var categoryUsages = categoryLimits.Select(c => new CategoryBudgetUsage
            {
                Category = c.Category,
                MonthlyLimit = c.MonthlyLimit,
                Spent = categoryExpenses.GetValueOrDefault(c.Category, 0)
            }).ToList();

            var currency = await _profileService.GetCurrencySymbolAsync(userId);

            var vm = new DashboardViewModel
            {
                TotalExpenses      = totalExpenses,
                TotalTransactions  = totalTransactions,
                HighestExpense     = highestExpense,
                TopCategory        = topCategory,
                RecentExpenses     = recentExpenses,
                CategoryExpenses   = categoryExpenses,
                MonthlyBudget      = monthly,
                RemainingBudget    = remaining,
                SpendingPercentage = pct,
                DisplayMonth       = displayMonth,
                DisplayYear        = displayYear,
                AlertLevel         = alertLevel,
                DailyAverage       = dailyAvg,
                ProjectedMonthTotal = projected,
                ForecastExceedDay  = forecastExceedDay,
                MonthlyTrend       = trend,
                TopSavingsGoals    = topGoals,
                CategoryBudgetUsages = categoryUsages,
                CurrencySymbol     = currency
            };

            return View(vm);
        }

        private async Task ApplyRecurringExpensesAsync(string userId, DateTime now)
        {
            var actives = await _context.RecurringExpenses
                .Where(r => r.UserId == userId && r.IsActive)
                .ToListAsync();

            bool anyAdded = false;
            foreach (var r in actives)
            {
                bool alreadyApplied = r.LastAppliedMonth == now.Month && r.LastAppliedYear == now.Year;
                if (!alreadyApplied && now.Day >= r.DayOfMonth)
                {
                    _context.Expenses.Add(new Expense
                    {
                        Title    = r.Title,
                        Amount   = r.Amount,
                        Category = r.Category,
                        Date     = new DateTime(now.Year, now.Month, r.DayOfMonth),
                        Notes    = $"Auto-added (recurring): {r.Notes}",
                        UserId   = userId
                    });
                    r.LastAppliedMonth = now.Month;
                    r.LastAppliedYear  = now.Year;
                    anyAdded = true;
                }
            }
            if (anyAdded)
                await _context.SaveChangesAsync();
        }
    }
}
