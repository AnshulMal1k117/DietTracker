using System.Text.Json;
using DietTracker.Models;

namespace DietTracker.Services;

public sealed class JsonMealStore : IMealStore
{
    public const int DefaultDailyCalorieGoal = 2000;
    public const int MinCalorieGoal = 500;
    public const int MaxCalorieGoal = 10000;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true
    };

    private readonly string _filePath;
    private readonly object _sync = new();
    private DietDataSnapshot _data;

    public JsonMealStore(string filePath)
    {
        if (string.IsNullOrWhiteSpace(filePath))
        {
            throw new ArgumentException("Data file path cannot be empty.", nameof(filePath));
        }

        _filePath = filePath;
        _data = LoadFromDisk();
    }

    public IReadOnlyList<MealEntry> GetMealsForDate(DateOnly date)
    {
        lock (_sync)
        {
            return _data.Meals
                .Where(m => m.Date == date)
                .OrderBy(m => m.MealType)
                .ThenBy(m => m.Name, StringComparer.OrdinalIgnoreCase)
                .Select(Clone)
                .ToList();
        }
    }

    public MealEntry? GetById(Guid id)
    {
        lock (_sync)
        {
            MealEntry? found = _data.Meals.FirstOrDefault(m => m.Id == id);
            return found is null ? null : Clone(found);
        }
    }

    public MealEntry Add(MealEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);

        lock (_sync)
        {
            var stored = Clone(entry);
            stored.Id = entry.Id == Guid.Empty ? Guid.NewGuid() : entry.Id;
            stored.Name = stored.Name.Trim();
            stored.Notes = string.IsNullOrWhiteSpace(stored.Notes) ? null : stored.Notes.Trim();

            _data.Meals.Add(stored);
            SaveToDisk();
            return Clone(stored);
        }
    }

    public bool Update(MealEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);

        lock (_sync)
        {
            int index = _data.Meals.FindIndex(m => m.Id == entry.Id);
            if (index < 0)
            {
                return false;
            }

            var updated = Clone(entry);
            updated.Name = updated.Name.Trim();
            updated.Notes = string.IsNullOrWhiteSpace(updated.Notes) ? null : updated.Notes.Trim();

            _data.Meals[index] = updated;
            SaveToDisk();
            return true;
        }
    }

    public bool Delete(Guid id)
    {
        lock (_sync)
        {
            int removed = _data.Meals.RemoveAll(m => m.Id == id);
            if (removed == 0)
            {
                return false;
            }

            SaveToDisk();
            return true;
        }
    }

    public int GetDailyCalorieGoal()
    {
        lock (_sync)
        {
            return _data.DailyCalorieGoal;
        }
    }

    public void SetDailyCalorieGoal(int goal)
    {
        if (goal < MinCalorieGoal || goal > MaxCalorieGoal)
        {
            throw new ArgumentOutOfRangeException(
                nameof(goal),
                $"Daily calorie goal must be between {MinCalorieGoal} and {MaxCalorieGoal}.");
        }

        lock (_sync)
        {
            _data.DailyCalorieGoal = goal;
            SaveToDisk();
        }
    }

    public DailySummaryViewModel BuildDailySummary(DateOnly date)
    {
        lock (_sync)
        {
            List<MealEntry> meals = _data.Meals
                .Where(m => m.Date == date)
                .OrderBy(m => m.MealType)
                .ThenBy(m => m.Name, StringComparer.OrdinalIgnoreCase)
                .Select(Clone)
                .ToList();

            return new DailySummaryViewModel
            {
                SelectedDate = date,
                DailyCalorieGoal = _data.DailyCalorieGoal,
                Meals = meals,
                TotalCalories = meals.Sum(m => m.Calories),
                TotalProtein = Math.Round(meals.Sum(m => m.ProteinGrams), 1),
                TotalCarbs = Math.Round(meals.Sum(m => m.CarbsGrams), 1),
                TotalFat = Math.Round(meals.Sum(m => m.FatGrams), 1)
            };
        }
    }

    private DietDataSnapshot LoadFromDisk()
    {
        if (!File.Exists(_filePath))
        {
            return new DietDataSnapshot();
        }

        string json = File.ReadAllText(_filePath);
        if (string.IsNullOrWhiteSpace(json))
        {
            return new DietDataSnapshot();
        }

        DietDataSnapshot? snapshot = JsonSerializer.Deserialize<DietDataSnapshot>(json, JsonOptions);
        if (snapshot is null)
        {
            return new DietDataSnapshot();
        }

        snapshot.DailyCalorieGoal = snapshot.DailyCalorieGoal is >= MinCalorieGoal and <= MaxCalorieGoal
            ? snapshot.DailyCalorieGoal
            : DefaultDailyCalorieGoal;
        snapshot.Meals ??= new List<MealEntry>();
        return snapshot;
    }

    private void SaveToDisk()
    {
        string? directory = Path.GetDirectoryName(_filePath);
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        string tempPath = $"{_filePath}.tmp";
        string json = JsonSerializer.Serialize(_data, JsonOptions);
        File.WriteAllText(tempPath, json);
        File.Move(tempPath, _filePath, overwrite: true);
    }

    private static MealEntry Clone(MealEntry entry) => new()
    {
        Id = entry.Id,
        Name = entry.Name,
        MealType = entry.MealType,
        Date = entry.Date,
        Calories = entry.Calories,
        ProteinGrams = entry.ProteinGrams,
        CarbsGrams = entry.CarbsGrams,
        FatGrams = entry.FatGrams,
        Notes = entry.Notes
    };

    private sealed class DietDataSnapshot
    {
        public int DailyCalorieGoal { get; set; } = DefaultDailyCalorieGoal;
        public List<MealEntry> Meals { get; set; } = new();
    }
}
