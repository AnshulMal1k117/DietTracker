namespace DietTracker.Models;

public sealed class DailySummaryViewModel
{
    public DateOnly SelectedDate { get; init; }
    public int DailyCalorieGoal { get; init; }
    public IReadOnlyList<MealEntry> Meals { get; init; } = Array.Empty<MealEntry>();
    public int TotalCalories { get; init; }
    public double TotalProtein { get; init; }
    public double TotalCarbs { get; init; }
    public double TotalFat { get; init; }
    public int RemainingCalories => DailyCalorieGoal - TotalCalories;
    public int ProgressPercent => DailyCalorieGoal <= 0
        ? 0
        : (int)Math.Clamp(Math.Round((double)TotalCalories / DailyCalorieGoal * 100), 0, 100);
    public bool IsOverGoal => TotalCalories > DailyCalorieGoal;
}
