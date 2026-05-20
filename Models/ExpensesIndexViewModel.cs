namespace StudentBudgetSystem.Models
{
    public class ExpensesIndexViewModel
    {
        public List<Expense> Expenses { get; set; } = new();
        public string? Search { get; set; }
        public string? Category { get; set; }
        public DateTime? From { get; set; }
        public DateTime? To { get; set; }
        public decimal? MinAmount { get; set; }
        public decimal? MaxAmount { get; set; }
        public string SortBy { get; set; } = "Date";
        public string SortDir { get; set; } = "desc";
        public List<string> Categories { get; set; } = new();
        public int TotalCount { get; set; }
        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 10;
        public string CurrencySymbol { get; set; } = "₹";

        public int TotalPages => TotalCount > 0 ? (int)Math.Ceiling(TotalCount / (double)PageSize) : 1;
        public bool ShowPagination => TotalCount > PageSize;
        public int StartIndex => TotalCount == 0 ? 0 : (Page - 1) * PageSize + 1;
        public int EndIndex => Math.Min(Page * PageSize, TotalCount);
    }
}
