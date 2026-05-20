namespace StudentBudgetSystem.Models
{
    public class DashboardViewModel
    {
        // ── Current month stats ──
        public decimal TotalExpenses { get; set; }
        public int TotalTransactions { get; set; }
        public decimal HighestExpense { get; set; }
        public string? TopCategory { get; set; }
        public List<Expense>? RecentExpenses { get; set; }
        public Dictionary<string, decimal>? CategoryExpenses { get; set; }

        // ── Budget ──
        public decimal MonthlyBudget { get; set; }
        public decimal RemainingBudget { get; set; }
        public decimal SpendingPercentage { get; set; }

        // ── Month context ──
        public int DisplayMonth { get; set; }
        public int DisplayYear { get; set; }
        public string DisplayMonthName => new DateTime(DisplayYear, DisplayMonth, 1).ToString("MMMM yyyy");

        // ── Budget alert (0 = none, 1 = warning 80%, 2 = exceeded 100%) ──
        public int AlertLevel { get; set; }

        // ── Spending forecast ──
        public decimal DailyAverage { get; set; }
        public decimal ProjectedMonthTotal { get; set; }
        public int? ForecastExceedDay { get; set; }   // null = won't exceed

        // ── Monthly trend (last 6 months) ──
        public List<MonthlyTrendPoint>? MonthlyTrend { get; set; }

        // ── Savings goals (top 2 active) ──
        public List<SavingsGoal>? TopSavingsGoals { get; set; }

        // ── Category budget limits ──
        public List<CategoryBudgetUsage>? CategoryBudgetUsages { get; set; }

        public string CurrencySymbol { get; set; } = "₹";
    }

    public class CategoryBudgetUsage
    {
        public string Category { get; set; } = string.Empty;
        public decimal MonthlyLimit { get; set; }
        public decimal Spent { get; set; }
        public decimal PercentUsed => MonthlyLimit > 0 ? (Spent / MonthlyLimit) * 100 : 0;
        public bool IsExceeded => Spent > MonthlyLimit;
    }

    public class MonthlyTrendPoint
    {
        public string Label { get; set; } = string.Empty;   // e.g. "Jan", "Feb"
        public decimal Amount { get; set; }
        public decimal Budget { get; set; }
    }
}
