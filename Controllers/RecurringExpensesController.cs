using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StudentBudgetSystem.Data;
using StudentBudgetSystem.Models;

namespace StudentBudgetSystem.Controllers
{
    [Authorize]
    public class RecurringExpensesController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<IdentityUser> _userManager;

        public RecurringExpensesController(ApplicationDbContext context, UserManager<IdentityUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        public async Task<IActionResult> Index()
        {
            var userId = _userManager.GetUserId(User);
            var list = await _context.RecurringExpenses
                .Where(r => r.UserId == userId)
                .OrderBy(r => r.DayOfMonth)
                .ToListAsync();
            return View(list);
        }

        public IActionResult Create() => View();

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("Title,Amount,Category,DayOfMonth,Notes,IsActive")] RecurringExpense model)
        {
            if (ModelState.IsValid)
            {
                model.UserId = _userManager.GetUserId(User);
                _context.RecurringExpenses.Add(model);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            return View(model);
        }

        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();
            var userId = _userManager.GetUserId(User);
            var item = await _context.RecurringExpenses.FirstOrDefaultAsync(r => r.Id == id && r.UserId == userId);
            if (item == null) return NotFound();
            return View(item);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("Id,Title,Amount,Category,DayOfMonth,Notes,IsActive")] RecurringExpense model)
        {
            if (id != model.Id) return NotFound();
            var userId = _userManager.GetUserId(User);
            var existing = await _context.RecurringExpenses.FirstOrDefaultAsync(r => r.Id == id && r.UserId == userId);
            if (existing == null) return NotFound();

            if (ModelState.IsValid)
            {
                existing.Title      = model.Title;
                existing.Amount     = model.Amount;
                existing.Category   = model.Category;
                existing.DayOfMonth = model.DayOfMonth;
                existing.Notes      = model.Notes;
                existing.IsActive   = model.IsActive;
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var userId = _userManager.GetUserId(User);
            var item = await _context.RecurringExpenses.FirstOrDefaultAsync(r => r.Id == id && r.UserId == userId);
            if (item != null)
            {
                _context.RecurringExpenses.Remove(item);
                await _context.SaveChangesAsync();
            }
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleActive(int id)
        {
            var userId = _userManager.GetUserId(User);
            var item = await _context.RecurringExpenses.FirstOrDefaultAsync(r => r.Id == id && r.UserId == userId);
            if (item != null)
            {
                item.IsActive = !item.IsActive;
                await _context.SaveChangesAsync();
            }
            return RedirectToAction(nameof(Index));
        }
    }
}
