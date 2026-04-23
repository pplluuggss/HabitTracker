using System;
using System.Collections.Generic;

namespace HabitTracker.Models
{
    public class Habit
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public string Name { get; set; }
        public string Icon { get; set; } = "icon_habit.png";
        public List<DateTime> CompletedDates { get; set; } = new List<DateTime>();
        public bool IsCompletedToday { get; set; } = false;
    }
}

namespace HabitTracker.Services
{
    using System.Text.Json;
    using Microsoft.Maui.Storage;
    using HabitTracker.Models;

    public static class DataService
    {
        const string HabitsFile = "habits.json";
        const string WakeKey = "WakeTime";
        const string SleepKey = "SleepTime";

        static string GetDataPath() => System.IO.Path.Combine(FileSystem.AppDataDirectory, HabitsFile);

        public static TimeSpan GetWakeTime()
        {
            var s = Preferences.Get(WakeKey, "07:00");
            if (TimeSpan.TryParse(s, out var ts)) return ts;
            return TimeSpan.FromHours(7);
        }

        public static void SetWakeTime(TimeSpan time) => Preferences.Set(WakeKey, time.ToString(@"hh\:mm"));

        public static TimeSpan GetSleepTime()
        {
            var s = Preferences.Get(SleepKey, "23:00");
            if (TimeSpan.TryParse(s, out var ts)) return ts;
            return TimeSpan.FromHours(23);
        }

        public static void SetSleepTime(TimeSpan time) => Preferences.Set(SleepKey, time.ToString(@"hh\:mm"));

        public static List<Habit> LoadHabits()
        {
            try
            {
                var path = GetDataPath();
                if (!System.IO.File.Exists(path)) return new List<Habit>();
                var json = System.IO.File.ReadAllText(path);
                var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
                return JsonSerializer.Deserialize<List<Habit>>(json, options) ?? new List<Habit>();
            }
            catch
            {
                return new List<Habit>();
            }
        }

        public static void SaveHabits(List<Habit> habits)
        {
            try
            {
                var path = GetDataPath();
                var options = new JsonSerializerOptions { WriteIndented = true };
                System.IO.File.WriteAllText(path, JsonSerializer.Serialize(habits, options));
            }
            catch
            {
            }
        }

        public static string CreateBackup()
        {
            try
            {
                var path = GetDataPath();
                if (!System.IO.File.Exists(path))
                {
                    System.IO.File.WriteAllText(path, "[]");
                }
                var backupName = $"habits_backup_{DateTime.Now:yyyyMMddHHmmss}.json";
                var backupPath = System.IO.Path.Combine(Microsoft.Maui.Storage.FileSystem.AppDataDirectory, backupName);
                System.IO.File.Copy(path, backupPath, true);
                return backupPath;
            }
            catch
            {
                return null;
            }
        }
    }
}

namespace HabitTracker
{
    using System.Linq;

    public class StatisticsPage : Microsoft.Maui.Controls.ContentPage
    {
        readonly Microsoft.Maui.Controls.Label TotalHabitsLabel;
        readonly Microsoft.Maui.Controls.Label TotalCompletionsLabel;
        readonly Microsoft.Maui.Controls.Label AverageLabel;
        readonly Microsoft.Maui.Controls.CollectionView HabitsList;

        public StatisticsPage()
        {
            Title = "Статистика";

            TotalHabitsLabel = new Microsoft.Maui.Controls.Label { FontAttributes = Microsoft.Maui.Controls.FontAttributes.Bold };
            TotalCompletionsLabel = new Microsoft.Maui.Controls.Label();
            AverageLabel = new Microsoft.Maui.Controls.Label();
            HabitsList = new Microsoft.Maui.Controls.CollectionView
            {
                ItemTemplate = new Microsoft.Maui.Controls.DataTemplate(() =>
                {
                    var grid = new Microsoft.Maui.Controls.Grid { Padding = 6 };
                    var name = new Microsoft.Maui.Controls.Label();
                    var count = new Microsoft.Maui.Controls.Label { HorizontalOptions = Microsoft.Maui.Controls.LayoutOptions.End };
                    name.SetBinding(Microsoft.Maui.Controls.Label.TextProperty, "Name");
                    count.SetBinding(Microsoft.Maui.Controls.Label.TextProperty, "Count");
                    grid.Add(name);
                    grid.Add(count);
                    return grid;
                })
            };

            Content = new Microsoft.Maui.Controls.ScrollView
            {
                Content = new Microsoft.Maui.Controls.VerticalStackLayout
                {
                    Padding = 12,
                    Children =
                    {
                        TotalHabitsLabel,
                        TotalCompletionsLabel,
                        AverageLabel,
                        HabitsList
                    }
                }
            };
        }

        protected override void OnAppearing()
        {
            base.OnAppearing();
            LoadStatistics();
        }

        void LoadStatistics()
        {
            var habits = Services.DataService.LoadHabits();
            var total = habits.Count;
            var totalCompletions = habits.Sum(h => h.CompletedDates?.Count ?? 0);
            var avg = total == 0 ? 0 : (double)totalCompletions / total;

            TotalHabitsLabel.Text = $"Привычек: {total}";
            TotalCompletionsLabel.Text = $"Всего выполнений: {totalCompletions}";
            AverageLabel.Text = $"Среднее на привычку: {avg:0.##}";

            HabitsList.ItemsSource = habits.Select(h => new { Name = h.Name, Count = h.CompletedDates?.Count ?? 0 });
        }
    }
}
