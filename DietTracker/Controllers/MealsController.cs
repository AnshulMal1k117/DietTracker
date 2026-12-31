using System.Globalization;
using DietTracker.Models;
using DietTracker.Services;
using Microsoft.AspNetCore.Mvc;

namespace DietTracker.Controllers;

public class MealsController : Controller
{
    private readonly IMealStore _mealStore;

    public MealsController(IMealStore mealStore)
    {
        _mealStore = mealStore;
    }

    [HttpGet]
    public IActionResult Create(DateOnly? date)
    {
        var model = new MealEntry
        {
            Date = date ?? DateOnly.FromDateTime(DateTime.Today)
        };
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Create(MealEntry entry)
    {
        ValidateEntryExtras(entry);
        if (!ModelState.IsValid)
        {
            return View(entry);
        }

        MealEntry saved = _mealStore.Add(entry);
        TempData["StatusMessage"] = $"Logged \"{saved.Name}\" ({saved.Calories:N0} kcal).";
        return RedirectToDashboard(saved.Date);
    }

    [HttpGet]
    public IActionResult Edit(Guid id)
    {
        MealEntry? existing = _mealStore.GetById(id);
        if (existing is null)
        {
            return NotFound();
        }

        return View(existing);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Edit(Guid id, MealEntry entry)
    {
        if (id != entry.Id)
        {
            return BadRequest();
        }

        ValidateEntryExtras(entry);
        if (!ModelState.IsValid)
        {
            return View(entry);
        }

        if (!_mealStore.Update(entry))
        {
            return NotFound();
        }

        TempData["StatusMessage"] = $"Updated \"{entry.Name.Trim()}\".";
        return RedirectToDashboard(entry.Date);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Delete(Guid id, DateOnly? date)
    {
        MealEntry? existing = _mealStore.GetById(id);
        DateOnly targetDate = date ?? existing?.Date ?? DateOnly.FromDateTime(DateTime.Today);

        if (_mealStore.Delete(id))
        {
            string label = existing is not null ? $"\"{existing.Name}\"" : "Meal entry";
            TempData["StatusMessage"] = $"Removed {label}.";
        }
        else
        {
            TempData["ErrorMessage"] = "That meal entry could not be found or was already removed.";
        }

        return RedirectToDashboard(targetDate);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult UpdateGoal(int dailyCalorieGoal, DateOnly? date)
    {
        DateOnly targetDate = date ?? DateOnly.FromDateTime(DateTime.Today);
        if (dailyCalorieGoal is < JsonMealStore.MinCalorieGoal or > JsonMealStore.MaxCalorieGoal)
        {
            TempData["ErrorMessage"] =
                $"Daily calorie goal must be between {JsonMealStore.MinCalorieGoal:N0} and {JsonMealStore.MaxCalorieGoal:N0} kcal.";
            return RedirectToDashboard(targetDate);
        }

        _mealStore.SetDailyCalorieGoal(dailyCalorieGoal);
        TempData["StatusMessage"] = $"Daily calorie goal updated to {dailyCalorieGoal:N0} kcal.";
        return RedirectToDashboard(targetDate);
    }

    private void ValidateEntryExtras(MealEntry entry)
    {
        if (string.IsNullOrWhiteSpace(entry.Name))
        {
            ModelState.AddModelError(nameof(entry.Name), "Please enter a meal name.");
        }

        if (!Enum.IsDefined(entry.MealType))
        {
            ModelState.AddModelError(nameof(entry.MealType), "Please choose a valid meal type.");
        }

        if (!double.IsFinite(entry.ProteinGrams))
        {
            ModelState.AddModelError(nameof(entry.ProteinGrams), "Protein must be a valid number.");
        }

        if (!double.IsFinite(entry.CarbsGrams))
        {
            ModelState.AddModelError(nameof(entry.CarbsGrams), "Carbs must be a valid number.");
        }

        if (!double.IsFinite(entry.FatGrams))
        {
            ModelState.AddModelError(nameof(entry.FatGrams), "Fat must be a valid number.");
        }
    }

    private RedirectToActionResult RedirectToDashboard(DateOnly date) =>
        RedirectToAction("Index", "Home", new { date = date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) });
}
