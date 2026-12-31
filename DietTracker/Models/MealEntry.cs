using System.ComponentModel.DataAnnotations;

namespace DietTracker.Models;

public sealed class MealEntry
{
    public Guid Id { get; set; } = Guid.NewGuid();

    [Required(ErrorMessage = "Please enter a meal name.")]
    [StringLength(100, MinimumLength = 1, ErrorMessage = "Meal name must be between 1 and 100 characters.")]
    public string Name { get; set; } = string.Empty;

    [Display(Name = "Meal Type")]
    public MealType MealType { get; set; } = MealType.Breakfast;

    [Required]
    [DataType(DataType.Date)]
    public DateOnly Date { get; set; } = DateOnly.FromDateTime(DateTime.Today);

    [Range(0, 10000, ErrorMessage = "Calories must be between 0 and 10,000.")]
    public int Calories { get; set; }

    [Display(Name = "Protein (g)")]
    [Range(0, 1000, ErrorMessage = "Protein must be between 0 and 1,000 g.")]
    public double ProteinGrams { get; set; }

    [Display(Name = "Carbs (g)")]
    [Range(0, 1000, ErrorMessage = "Carbs must be between 0 and 1,000 g.")]
    public double CarbsGrams { get; set; }

    [Display(Name = "Fat (g)")]
    [Range(0, 1000, ErrorMessage = "Fat must be between 0 and 1,000 g.")]
    public double FatGrams { get; set; }

    [StringLength(300, ErrorMessage = "Notes cannot exceed 300 characters.")]
    public string? Notes { get; set; }
}
