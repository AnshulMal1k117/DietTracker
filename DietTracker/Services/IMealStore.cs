using DietTracker.Models;

namespace DietTracker.Services;

public interface IMealStore
{
    IReadOnlyList<MealEntry> GetMealsForDate(DateOnly date);
    MealEntry? GetById(Guid id);
    MealEntry Add(MealEntry entry);
    bool Update(MealEntry entry);
    bool Delete(Guid id);
    int GetDailyCalorieGoal();
    void SetDailyCalorieGoal(int goal);
    DailySummaryViewModel BuildDailySummary(DateOnly date);
}
