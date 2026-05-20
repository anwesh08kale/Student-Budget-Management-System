namespace StudentBudgetSystem.Models
{
    public class CategoryBudgetIndexViewModel
    {
        public List<CategoryBudgetRow> Rows { get; set; } = new();
        public string CurrencySymbol { get; set; } = "₹";
    }

    public class CategoryBudgetRow
    {
        public int Id { get; set; }
        public string Category { get; set; } = string.Empty;
        public decimal MonthlyLimit { get; set; }
        public decimal CurrentMonthSpent { get; set; }
        public decimal PercentUsed => MonthlyLimit > 0 ? (CurrentMonthSpent / MonthlyLimit) * 100 : 0;
        public bool IsExceeded => CurrentMonthSpent > MonthlyLimit;
    }
}
