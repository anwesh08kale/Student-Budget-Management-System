using System.ComponentModel.DataAnnotations;

namespace StudentBudgetSystem.Models
{
    public class UserProfile
    {
        public int Id { get; set; }

        public string? UserId { get; set; }

        [Required]
        [StringLength(100)]
        public string DisplayName { get; set; } = string.Empty;

        [Required]
        [StringLength(5)]
        public string CurrencySymbol { get; set; } = "₹";

        [StringLength(3)]
        public string AvatarInitials { get; set; } = string.Empty;
    }
}
