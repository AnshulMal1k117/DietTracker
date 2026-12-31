using System.ComponentModel.DataAnnotations;
using DietTracker.Controllers;
using DietTracker.Models;
using DietTracker.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;

var passed = 0;

void RunTest(string name, Action test)
{
    string tempDir = Path.Combine(Path.GetTempPath(), $"diettracker-test-{Guid.NewGuid():N}");
    Directory.CreateDirectory(tempDir);
    try
    {
        test();
        passed++;
        Console.WriteLine($"PASS: {name}");
    }
    finally
    {
        if (Directory.Exists(tempDir))
        {
            Directory.Delete(tempDir, recursive: true);
        }
    }
}

void AssertEqual<T>(T expected, T actual, string message)
{
    if (!EqualityComparer<T>.Default.Equals(expected, actual))
    {
        throw new Exception($"{message}. Expected: '{expected}', Actual: '{actual}'");
    }
}

void AssertTrue(bool condition, string message)
{
    if (!condition)
    {
        throw new Exception(message);
    }
}

string NewTempFile() => Path.Combine(Path.GetTempPath(), $"diettracker-{Guid.NewGuid():N}", "meals.json");

void CleanupTempFile(string path)
{
    string? dir = Path.GetDirectoryName(path);
    if (!string.IsNullOrEmpty(dir) && Directory.Exists(dir))
    {
        Directory.Delete(dir, recursive: true);
    }
}

TempDataDictionary CreateTempData() =>
    new(new DefaultHttpContext(), new StubTempDataProvider());

RunTest("JsonMealStore supports CRUD and persists across instances", () =>
{
    string path = NewTempFile();
    try
    {
        var today = new DateOnly(2026, 4, 10);
        var store = new JsonMealStore(path);

        MealEntry added = store.Add(new MealEntry
        {
            Name = "  Greek Yogurt  ",
            MealType = MealType.Breakfast,
            Date = today,
            Calories = 220,
            ProteinGrams = 18.5,
            CarbsGrams = 20,
            FatGrams = 6,
            Notes = "  with honey "
        });

        AssertEqual("Greek Yogurt", added.Name, "Name should be trimmed");
        AssertEqual("with honey", added.Notes, "Notes should be trimmed");

        var reloaded = new JsonMealStore(path);
        MealEntry? fetched = reloaded.GetById(added.Id);
        AssertTrue(fetched is not null, "Meal should persist across reload");
        AssertEqual(220, fetched!.Calories, "Calories mismatch");

        fetched.Calories = 250;
        AssertTrue(reloaded.Update(fetched), "Update should succeed");
        AssertEqual(250, new JsonMealStore(path).GetById(added.Id)!.Calories, "Updated calories should persist");

        AssertTrue(reloaded.Delete(added.Id), "Delete should succeed");
        AssertEqual(0, new JsonMealStore(path).GetMealsForDate(today).Count, "Deleted meal should not reappear");
    }
    finally
    {
        CleanupTempFile(path);
    }
});

RunTest("BuildDailySummary calculates totals, remaining calories, and goal progress", () =>
{
    string path = NewTempFile();
    try
    {
        var date = new DateOnly(2026, 4, 11);
        var store = new JsonMealStore(path);
        store.SetDailyCalorieGoal(1800);

        store.Add(new MealEntry { Name = "Eggs", MealType = MealType.Breakfast, Date = date, Calories = 400, ProteinGrams = 24, CarbsGrams = 4, FatGrams = 28 });
        store.Add(new MealEntry { Name = "Chicken Bowl", MealType = MealType.Lunch, Date = date, Calories = 750, ProteinGrams = 55.2, CarbsGrams = 68.4, FatGrams = 22.1 });
        store.Add(new MealEntry { Name = "Other Day Meal", MealType = MealType.Dinner, Date = date.AddDays(-1), Calories = 900 });

        DailySummaryViewModel summary = store.BuildDailySummary(date);
        AssertEqual(2, summary.Meals.Count, "Should only include selected date");
        AssertEqual(1150, summary.TotalCalories, "Total calories mismatch");
        AssertEqual(79.2, summary.TotalProtein, "Total protein mismatch");
        AssertEqual(72.4, summary.TotalCarbs, "Total carbs mismatch");
        AssertEqual(50.1, summary.TotalFat, "Total fat mismatch");
        AssertEqual(650, summary.RemainingCalories, "Remaining calories mismatch");
        AssertEqual(64, summary.ProgressPercent, "Progress percent mismatch");
        AssertTrue(!summary.IsOverGoal, "Should not be over goal");

        store.Add(new MealEntry { Name = "Dinner Pasta", MealType = MealType.Dinner, Date = date, Calories = 900 });
        DailySummaryViewModel over = store.BuildDailySummary(date);
        AssertTrue(over.IsOverGoal, "Should report over goal");
        AssertEqual(100, over.ProgressPercent, "Progress should clamp at 100");
        AssertEqual(-250, over.RemainingCalories, "Remaining should be negative when over goal");
    }
    finally
    {
        CleanupTempFile(path);
    }
});

RunTest("SetDailyCalorieGoal enforces valid bounds", () =>
{
    string path = NewTempFile();
    try
    {
        var store = new JsonMealStore(path);
        bool threwLow = false;
        try { store.SetDailyCalorieGoal(200); } catch (ArgumentOutOfRangeException) { threwLow = true; }
        AssertTrue(threwLow, "Goal below minimum should throw");

        bool threwHigh = false;
        try { store.SetDailyCalorieGoal(20000); } catch (ArgumentOutOfRangeException) { threwHigh = true; }
        AssertTrue(threwHigh, "Goal above maximum should throw");

        store.SetDailyCalorieGoal(2400);
        AssertEqual(2400, new JsonMealStore(path).GetDailyCalorieGoal(), "Goal should persist");
    }
    finally
    {
        CleanupTempFile(path);
    }
});

RunTest("MealEntry DataAnnotations reject invalid entries", () =>
{
    var invalid = new MealEntry { Name = "", Calories = -50 };
    var results = new List<ValidationResult>();
    bool isValid = Validator.TryValidateObject(invalid, new ValidationContext(invalid), results, validateAllProperties: true);
    AssertTrue(!isValid, "Invalid meal should fail validation");
    AssertTrue(results.Count >= 2, "Expected errors for Name and Calories");
});

RunTest("HomeController and MealsController handle create, edit, goal, and delete flows", () =>
{
    string path = NewTempFile();
    try
    {
        var date = new DateOnly(2026, 4, 12);
        var store = new JsonMealStore(path);
        var home = new HomeController(store) { TempData = CreateTempData() };
        var meals = new MealsController(store) { TempData = CreateTempData() };

        var createResult = meals.Create(new MealEntry
        {
            Name = "Salmon Salad",
            MealType = MealType.Lunch,
            Date = date,
            Calories = 540,
            ProteinGrams = 42,
            CarbsGrams = 18,
            FatGrams = 30
        }) as RedirectToActionResult;

        AssertTrue(createResult is not null, "Create should redirect");
        AssertEqual("Index", createResult!.ActionName, "Redirect target mismatch");

        var dashboard = home.Index(date) as ViewResult;
        var summary = dashboard?.Model as DailySummaryViewModel;
        AssertTrue(summary is not null && summary.Meals.Count == 1, "Dashboard should show created meal");

        MealEntry created = summary!.Meals[0];
        created.Calories = 580;
        var editResult = meals.Edit(created.Id, created) as RedirectToActionResult;
        AssertTrue(editResult is not null, "Edit should redirect");
        AssertEqual(580, store.GetById(created.Id)!.Calories, "Edited calories should persist");

        var goalResult = meals.UpdateGoal(2200, date) as RedirectToActionResult;
        AssertTrue(goalResult is not null, "UpdateGoal should redirect");
        AssertEqual(2200, store.GetDailyCalorieGoal(), "Updated goal should persist");

        var deleteResult = meals.Delete(created.Id, date) as RedirectToActionResult;
        AssertTrue(deleteResult is not null, "Delete should redirect");
        AssertEqual(0, store.GetMealsForDate(date).Count, "Meal should be deleted");

        AssertTrue(meals.Edit(Guid.NewGuid()) is NotFoundResult, "Missing meal edit should return NotFound");
    }
    finally
    {
        CleanupTempFile(path);
    }
});

RunTest("JsonMealStore rejects negative values and DailySummary calculates macro splits", () =>
{
    string path = NewTempFile();
    try
    {
        var date = new DateOnly(2026, 4, 15);
        var store = new JsonMealStore(path);

        bool threwNegative = false;
        try
        {
            store.Add(new MealEntry { Name = "Bad", Date = date, Calories = -10 });
        }
        catch (ArgumentOutOfRangeException)
        {
            threwNegative = true;
        }
        AssertTrue(threwNegative, "Negative calories should throw");

        store.SetDailyCalorieGoal(1000);
        store.Add(new MealEntry
        {
            Name = "Steak Bowl",
            MealType = MealType.Dinner,
            Date = date,
            Calories = 1200,
            ProteinGrams = 50,
            CarbsGrams = 50,
            FatGrams = 20
        });

        DailySummaryViewModel summary = store.BuildDailySummary(date);
        AssertEqual(120, summary.RawProgressPercent, "Raw progress percent should reflect over-goal value");
        AssertEqual(100, summary.ProgressPercent, "Clamped progress percent should cap at 100");
        AssertEqual(100, summary.ProteinPercent + summary.CarbsPercent + summary.FatPercent, "Macro percents should sum to 100");
        AssertEqual(1, summary.GroupedMeals.Count, "Should group meals by MealType");
        AssertEqual(MealType.Dinner, summary.GroupedMeals[0].MealType, "Group meal type mismatch");

        var meals = new MealsController(store) { TempData = CreateTempData() };
        var missingDelete = meals.Delete(Guid.NewGuid(), date) as RedirectToActionResult;
        AssertTrue(missingDelete is not null, "Deleting missing meal should redirect");
        AssertTrue(meals.TempData["ErrorMessage"] is string, "Deleting missing meal should report an error message");
    }
    finally
    {
        CleanupTempFile(path);
    }
});

Console.WriteLine($"All {passed} tests passed.");

sealed class StubTempDataProvider : ITempDataProvider
{
    public IDictionary<string, object> LoadTempData(HttpContext context) => new Dictionary<string, object>();
    public void SaveTempData(HttpContext context, IDictionary<string, object> values) { }
}
