using System.ComponentModel.DataAnnotations;

namespace StudentBudgetSystem.Models
{
    public class Budget
    {
        public int Id { get; set; }

        [Required]
        public decimal MonthlyLimit { get; set; }

        public string? UserId { get; set; }
    }
}