using System.Diagnostics;
using DietTracker.Models;
using DietTracker.Services;
using Microsoft.AspNetCore.Mvc;

namespace DietTracker.Controllers;

public class HomeController : Controller
{
    private readonly IMealStore _mealStore;

    public HomeController(IMealStore mealStore)
    {
        _mealStore = mealStore;
    }

    public IActionResult Index(DateOnly? date)
    {
        DateOnly selectedDate = date ?? DateOnly.FromDateTime(DateTime.Today);
        DailySummaryViewModel summary = _mealStore.BuildDailySummary(selectedDate);
        return View(summary);
    }

    public IActionResult Privacy()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
