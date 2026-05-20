using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StudentBudgetSystem.Data;
using StudentBudgetSystem.Helpers;
using StudentBudgetSystem.Models;

namespace StudentBudgetSystem.Controllers
{
    [Authorize]
    public class MonthlySummaryController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<IdentityUser> _userManager;

        public MonthlySummaryController(ApplicationDbContext context, UserManager<IdentityUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        public async Task<IActionResult> Index(int? month, int? year)
        {
            var userId = _userManager.GetUserId(User);
            var now    = DateTime.Now;

            // Default to last month
            var target = new DateTime(now.Year, now.Month, 1).AddMonths(-1);
            int m = month ?? target.Month;
            int y = year  ?? target.Year;

            var expenses = await _context.Expenses
                .Where(e => e.UserId == userId && e.Date.Month == m && e.Date.Year == y)
                .OrderByDescending(e => e.Date)
                .ToListAsync();

            var budget   = await _context.Budgets.FirstOrDefaultAsync(b => b.UserId == userId);
            decimal limit = budget?.MonthlyLimit ?? 0;

            int daysInMonth = DateTime.DaysInMonth(y, m);
            decimal total   = expenses.Sum(e => e.Amount);

            var catBreakdown = expenses
                .GroupBy(e => e.Category)
                .ToDictionary(g => g.Key, g => g.Sum(e => e.Amount));

            // Prev / Next navigation
            var prev = new DateTime(y, m, 1).AddMonths(-1);
            var next = new DateTime(y, m, 1).AddMonths(1);
            bool hasNext = next <= new DateTime(now.Year, now.Month, 1);

            var vm = new MonthlySummaryViewModel
            {
                Month              = m,
                Year               = y,
                TotalSpent         = total,
                MonthlyBudget      = limit,
                TotalTransactions  = expenses.Count,
                HighestExpense     = expenses.Any() ? expenses.Max(e => e.Amount) : 0,
                TopCategory        = catBreakdown.OrderByDescending(k => k.Value).Select(k => k.Key).FirstOrDefault(),
                AverageDaily       = total / daysInMonth,
                CategoryBreakdown  = catBreakdown,
                AllExpenses        = expenses,
                PrevMonth          = prev.Month,
                PrevYear           = prev.Year,
                NextMonth          = next.Month,
                NextYear           = next.Year,
                HasNextMonth       = hasNext
            };

            return View(vm);
        }

        public async Task<IActionResult> ExportCsv(int? month, int? year)
        {
            var userId = _userManager.GetUserId(User);
            var now = DateTime.Now;
            var target = new DateTime(now.Year, now.Month, 1).AddMonths(-1);
            int m = month ?? target.Month;
            int y = year ?? target.Year;

            var expenses = await _context.Expenses
                .Where(e => e.UserId == userId && e.Date.Month == m && e.Date.Year == y)
                .OrderByDescending(e => e.Date)
                .ToListAsync();

            var bytes = CsvExportHelper.ToCsvBytes(expenses);
            var fileName = $"expenses-{y:0000}-{m:00}.csv";
            return File(bytes, "text/csv", fileName);
        }
    }
}
