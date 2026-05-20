using System.ComponentModel.DataAnnotations;

namespace StudentBudgetSystem.Models
{
    public class RecurringExpense
    {
        public int Id { get; set; }

        [Required]
        public string Title { get; set; } = string.Empty;

        [Required]
        public decimal Amount { get; set; }

        [Required]
        public string Category { get; set; } = string.Empty;

        // Day of month to auto-add (1–28)
        [Required]
        [Range(1, 28)]
        public int DayOfMonth { get; set; }

        public string? Notes { get; set; }

        public bool IsActive { get; set; } = true;

        // Track last month it was applied so we don't double-add
        public int? LastAppliedMonth { get; set; }
        public int? LastAppliedYear { get; set; }

        public string? UserId { get; set; }
    }
}
