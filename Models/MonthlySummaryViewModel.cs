namespace StudentBudgetSystem.Models
{
    public class MonthlySummaryViewModel
    {
        public int Month { get; set; }
        public int Year { get; set; }
        public string MonthName => new DateTime(Year, Month, 1).ToString("MMMM yyyy");

        public decimal TotalSpent { get; set; }
        public decimal MonthlyBudget { get; set; }
        public decimal Remaining => MonthlyBudget - TotalSpent;
        public decimal SpendingPercentage => MonthlyBudget > 0 ? (TotalSpent / MonthlyBudget) * 100 : 0;

        public int TotalTransactions { get; set; }
        public decimal HighestExpense { get; set; }
        public string? TopCategory { get; set; }
        public decimal AverageDaily { get; set; }

        public Dictionary<string, decimal>? CategoryBreakdown { get; set; }
        public List<Expense>? AllExpenses { get; set; }

        // Navigation
        public int PrevMonth { get; set; }
        public int PrevYear { get; set; }
        public int NextMonth { get; set; }
        public int NextYear { get; set; }
        public bool HasNextMonth { get; set; }
    }
}
