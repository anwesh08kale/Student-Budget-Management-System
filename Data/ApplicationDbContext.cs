using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using StudentBudgetSystem.Models;

namespace StudentBudgetSystem.Data
{
    public class ApplicationDbContext : IdentityDbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public DbSet<Expense> Expenses { get; set; }
        public DbSet<Budget> Budgets { get; set; }
        public DbSet<RecurringExpense> RecurringExpenses { get; set; }
        public DbSet<SavingsGoal> SavingsGoals { get; set; }
        public DbSet<CategoryBudget> CategoryBudgets { get; set; }
        public DbSet<UserProfile> UserProfiles { get; set; }
    }
}