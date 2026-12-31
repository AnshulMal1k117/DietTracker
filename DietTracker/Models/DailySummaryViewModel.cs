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
    public int RawProgressPercent => DailyCalorieGoal <= 0
        ? 0
        : (int)Math.Max(0, Math.Round((double)TotalCalories / DailyCalorieGoal * 100));
    public bool IsOverGoal => TotalCalories > DailyCalorieGoal;

    public double ProteinCalories => Math.Round(Math.Max(0, TotalProtein) * 4, 1);
    public double CarbsCalories => Math.Round(Math.Max(0, TotalCarbs) * 4, 1);
    public double FatCalories => Math.Round(Math.Max(0, TotalFat) * 9, 1);
    public double TotalMacroCalories => ProteinCalories + CarbsCalories + FatCalories;

    public int ProteinPercent => GetMacroPercent(MacroKind.Protein);
    public int CarbsPercent => GetMacroPercent(MacroKind.Carbs);
    public int FatPercent => GetMacroPercent(MacroKind.Fat);

    public IReadOnlyList<MealGroupSummary> GroupedMeals => Enum.GetValues<MealType>()
        .Select(type =>
        {
            List<MealEntry> items = Meals.Where(m => m.MealType == type).ToList();
            return new MealGroupSummary(type, items);
        })
        .Where(g => g.Meals.Count > 0)
        .ToList();

    private int GetMacroPercent(MacroKind kind)
    {
        double total = TotalMacroCalories;
        if (total <= 0)
        {
            return 0;
        }

        int protein = (int)Math.Round(ProteinCalories / total * 100);
        int carbs = (int)Math.Round(CarbsCalories / total * 100);
        int fat = (int)Math.Round(FatCalories / total * 100);

        // Normalize rounding drift on the largest component so non-zero percentages sum to 100.
        int drift = 100 - (protein + carbs + fat);
        if (drift != 0)
        {
            if (ProteinCalories >= CarbsCalories && ProteinCalories >= FatCalories)
            {
                protein = Math.Max(0, protein + drift);
            }
            else if (CarbsCalories >= FatCalories)
            {
                carbs = Math.Max(0, carbs + drift);
            }
            else
            {
                fat = Math.Max(0, fat + drift);
            }
        }

        return kind switch
        {
            MacroKind.Protein => protein,
            MacroKind.Carbs => carbs,
            MacroKind.Fat => fat,
            _ => 0
        };
    }

    private enum MacroKind
    {
        Protein,
        Carbs,
        Fat
    }
}

public sealed record MealGroupSummary(MealType MealType, IReadOnlyList<MealEntry> Meals)
{
    public int TotalCalories => Meals.Sum(m => m.Calories);
    public double TotalProtein => Math.Round(Meals.Sum(m => m.ProteinGrams), 1);
    public double TotalCarbs => Math.Round(Meals.Sum(m => m.CarbsGrams), 1);
    public double TotalFat => Math.Round(Meals.Sum(m => m.FatGrams), 1);
}
