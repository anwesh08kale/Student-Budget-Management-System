using System.ComponentModel.DataAnnotations;

namespace StudentBudgetSystem.Models
{
    public class CategoryBudget
    {
        public int Id { get; set; }

        [Required]
        public string Category { get; set; } = string.Empty;

        [Required]
        [Range(0.01, double.MaxValue)]
        public decimal MonthlyLimit { get; set; }

        public string? UserId { get; set; }
    }
}
