using System.ComponentModel.DataAnnotations;

namespace StudentBudgetSystem.Models
{
    public class SavingsGoal
    {
        public int Id { get; set; }

        [Required]
        public string Title { get; set; } = string.Empty;

        [Required]
        [Range(0.01, double.MaxValue)]
        public decimal TargetAmount { get; set; }

        [Range(0, double.MaxValue)]
        public decimal SavedAmount { get; set; }

        public DateTime? Deadline { get; set; }

        public string? Notes { get; set; }

        public string? UserId { get; set; }
    }
}
