# DietTracker

An ASP.NET Core 10.0 MVC web app for logging daily meals, tracking macronutrients, and monitoring daily calorie goals.

## Features

- Daily nutrition dashboard with date navigation (Prev / Go / Today / Next)
- Configurable daily calorie goal with live remaining calories and progress bar
- Full meal CRUD (Breakfast, Lunch, Dinner, Snack) with calorie, protein, carbs, fat, and notes fields
- Client- and server-side form validation with anti-forgery protection
- Atomic JSON file persistence stored locally in `App_Data/meals.json`

## Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)

## Build, Run, and Test

```powershell
dotnet build DietTracker.sln
dotnet run --project DietTracker/DietTracker.csproj
dotnet run --project DietTracker.Tests/DietTracker.Tests.csproj
```

Optional: override the storage file path using `DietTracker__DataFilePath` (defaults to `App_Data/meals.json`).
