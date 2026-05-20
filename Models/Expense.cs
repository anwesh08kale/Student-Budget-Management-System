using System.ComponentModel.DataAnnotations;

namespace StudentBudgetSystem.Models
{
    public class Expense
    {
        public int Id { get; set; }

        [Required]
        public string Title { get; set; } = string.Empty;

        [Required]
        public decimal Amount { get; set; }

        [Required]
        public string Category { get; set; } = string.Empty;

        public DateTime Date { get; set; } = DateTime.Now;

        public string? Notes { get; set; }
        public string? UserId { get; set; } 
    }
}