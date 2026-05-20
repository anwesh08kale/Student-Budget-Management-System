using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StudentBudgetSystem.Data;
using StudentBudgetSystem.Helpers;
using StudentBudgetSystem.Models;
using StudentBudgetSystem.Services;

namespace StudentBudgetSystem.Controllers
{
    [Authorize]
    public class ExpensesController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<IdentityUser> _userManager;
        private readonly IUserProfileService _profileService;

        public ExpensesController(
            ApplicationDbContext context,
            UserManager<IdentityUser> userManager,
            IUserProfileService profileService)
        {
            _context = context;
            _userManager = userManager;
            _profileService = profileService;
        }

        public async Task<IActionResult> Index(
            string? search,
            string? category,
            DateTime? from,
            DateTime? to,
            decimal? minAmount,
            decimal? maxAmount,
            string? sortBy,
            string? sortDir,
            int page = 1)
        {
            var userId = _userManager.GetUserId(User);
            var query = BuildFilteredQuery(userId!, search, category, from, to, minAmount, maxAmount);

            var categories = await _context.Expenses
                .Where(e => e.UserId == userId)
                .Select(e => e.Category)
                .Distinct()
                .OrderBy(c => c)
                .ToListAsync();

            var totalCount = await query.CountAsync();
            var sorted = ApplySorting(query, sortBy, sortDir);

            const int pageSize = 10;
            page = Math.Max(1, page);
            var expenses = await sorted
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            var vm = new ExpensesIndexViewModel
            {
                Expenses = expenses,
                Search = search,
                Category = category,
                From = from,
                To = to,
                MinAmount = minAmount,
                MaxAmount = maxAmount,
                SortBy = NormalizeSortBy(sortBy),
                SortDir = NormalizeSortDir(sortDir),
                Categories = categories,
                TotalCount = totalCount,
                Page = page,
                PageSize = pageSize,
                CurrencySymbol = await _profileService.GetCurrencySymbolAsync(userId)
            };

            return View(vm);
        }

        public async Task<IActionResult> ExportCsv(
            string? search,
            string? category,
            DateTime? from,
            DateTime? to,
            decimal? minAmount,
            decimal? maxAmount,
            string? sortBy,
            string? sortDir)
        {
            var userId = _userManager.GetUserId(User);
            var query = BuildFilteredQuery(userId!, search, category, from, to, minAmount, maxAmount);
            var expenses = await ApplySorting(query, sortBy, sortDir).ToListAsync();

            var bytes = CsvExportHelper.ToCsvBytes(expenses);
            var fileName = $"expenses-{DateTime.Now:yyyy-MM}.csv";
            return File(bytes, "text/csv", fileName);
        }

        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
                return NotFound();

            var userId = _userManager.GetUserId(User);
            var expense = await _context.Expenses
                .FirstOrDefaultAsync(m => m.Id == id && m.UserId == userId);
            if (expense == null)
                return NotFound();

            return View(expense);
        }

        public IActionResult Create()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("Id,Title,Amount,Category,Date,Notes")] Expense expense)
        {
            if (ModelState.IsValid)
            {
                expense.UserId = _userManager.GetUserId(User);
                _context.Add(expense);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            return View(expense);
        }

        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
                return NotFound();

            var userId = _userManager.GetUserId(User);
            var expense = await _context.Expenses
                .FirstOrDefaultAsync(m => m.Id == id && m.UserId == userId);
            if (expense == null)
                return NotFound();

            return View(expense);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("Id,Title,Amount,Category,Date,Notes")] Expense expense)
        {
            if (id != expense.Id)
                return NotFound();

            var userId = _userManager.GetUserId(User);
            var existingExpense = await _context.Expenses
                .FirstOrDefaultAsync(e => e.Id == id && e.UserId == userId);

            if (existingExpense == null)
                return NotFound();

            if (ModelState.IsValid)
            {
                try
                {
                    existingExpense.Title = expense.Title;
                    existingExpense.Amount = expense.Amount;
                    existingExpense.Category = expense.Category;
                    existingExpense.Date = expense.Date;
                    existingExpense.Notes = expense.Notes;

                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!ExpenseExists(expense.Id))
                        return NotFound();
                    throw;
                }

                return RedirectToAction(nameof(Index));
            }

            return View(expense);
        }

        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
                return NotFound();

            var userId = _userManager.GetUserId(User);
            var expense = await _context.Expenses
                .FirstOrDefaultAsync(m => m.Id == id && m.UserId == userId);
            if (expense == null)
                return NotFound();

            return View(expense);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var userId = _userManager.GetUserId(User);
            var expense = await _context.Expenses
                .FirstOrDefaultAsync(e => e.Id == id && e.UserId == userId);

            if (expense != null)
            {
                _context.Expenses.Remove(expense);
                await _context.SaveChangesAsync();
            }

            return RedirectToAction(nameof(Index));
        }

        private IQueryable<Expense> BuildFilteredQuery(
            string userId,
            string? search,
            string? category,
            DateTime? from,
            DateTime? to,
            decimal? minAmount,
            decimal? maxAmount)
        {
            var query = _context.Expenses.Where(e => e.UserId == userId);

            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim();
                query = query.Where(e =>
                    e.Title.Contains(term) ||
                    (e.Notes != null && e.Notes.Contains(term)));
            }

            if (!string.IsNullOrWhiteSpace(category))
                query = query.Where(e => e.Category == category);

            if (from.HasValue)
                query = query.Where(e => e.Date.Date >= from.Value.Date);

            if (to.HasValue)
                query = query.Where(e => e.Date.Date <= to.Value.Date);

            if (minAmount.HasValue)
                query = query.Where(e => e.Amount >= minAmount.Value);

            if (maxAmount.HasValue)
                query = query.Where(e => e.Amount <= maxAmount.Value);

            return query;
        }

        private static IQueryable<Expense> ApplySorting(
            IQueryable<Expense> query,
            string? sortBy,
            string? sortDir)
        {
            var column = NormalizeSortBy(sortBy);
            var descending = NormalizeSortDir(sortDir) == "desc";

            return column switch
            {
                "Title" => descending ? query.OrderByDescending(e => e.Title) : query.OrderBy(e => e.Title),
                "Amount" => descending ? query.OrderByDescending(e => e.Amount) : query.OrderBy(e => e.Amount),
                "Category" => descending ? query.OrderByDescending(e => e.Category) : query.OrderBy(e => e.Category),
                _ => descending ? query.OrderByDescending(e => e.Date) : query.OrderBy(e => e.Date)
            };
        }

        private static string NormalizeSortBy(string? sortBy) =>
            sortBy?.ToLowerInvariant() switch
            {
                "title" => "Title",
                "amount" => "Amount",
                "category" => "Category",
                _ => "Date"
            };

        private static string NormalizeSortDir(string? sortDir) =>
            string.Equals(sortDir, "asc", StringComparison.OrdinalIgnoreCase) ? "asc" : "desc";

        private bool ExpenseExists(int id)
        {
            var userId = _userManager.GetUserId(User);
            return _context.Expenses.Any(e => e.Id == id && e.UserId == userId);
        }
    }
}
