namespace StudentBudgetSystem.Models
{
    public class SavingsGoalsIndexViewModel
    {
        public List<SavingsGoal> Goals { get; set; } = new();
        public string CurrencySymbol { get; set; } = "₹";
    }
}
