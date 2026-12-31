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
        if (!ModelState.IsValid)
        {
            return View(entry);
        }

        _mealStore.Add(entry);
        TempData["StatusMessage"] = $"Logged \"{entry.Name.Trim()}\" ({entry.Calories} kcal).";
        return RedirectToAction("Index", "Home", new { date = entry.Date.ToString("yyyy-MM-dd") });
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

        if (!ModelState.IsValid)
        {
            return View(entry);
        }

        if (!_mealStore.Update(entry))
        {
            return NotFound();
        }

        TempData["StatusMessage"] = $"Updated \"{entry.Name.Trim()}\".";
        return RedirectToAction("Index", "Home", new { date = entry.Date.ToString("yyyy-MM-dd") });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Delete(Guid id, DateOnly? date)
    {
        DateOnly targetDate = date ?? _mealStore.GetById(id)?.Date ?? DateOnly.FromDateTime(DateTime.Today);
        if (_mealStore.Delete(id))
        {
            TempData["StatusMessage"] = "Meal entry removed.";
        }

        return RedirectToAction("Index", "Home", new { date = targetDate.ToString("yyyy-MM-dd") });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult UpdateGoal(int dailyCalorieGoal, DateOnly? date)
    {
        DateOnly targetDate = date ?? DateOnly.FromDateTime(DateTime.Today);
        if (dailyCalorieGoal is < JsonMealStore.MinCalorieGoal or > JsonMealStore.MaxCalorieGoal)
        {
            TempData["ErrorMessage"] =
                $"Daily calorie goal must be between {JsonMealStore.MinCalorieGoal} and {JsonMealStore.MaxCalorieGoal} kcal.";
            return RedirectToAction("Index", "Home", new { date = targetDate.ToString("yyyy-MM-dd") });
        }

        _mealStore.SetDailyCalorieGoal(dailyCalorieGoal);
        TempData["StatusMessage"] = $"Daily calorie goal updated to {dailyCalorieGoal:N0} kcal.";
        return RedirectToAction("Index", "Home", new { date = targetDate.ToString("yyyy-MM-dd") });
    }
}
