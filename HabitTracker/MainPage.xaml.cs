using System;
using System.Linq;
using System.Threading.Tasks;
using System.Collections.ObjectModel;
using HabitTracker.Models;
using HabitTracker.Services;

namespace HabitTracker
{
    public partial class MainPage : ContentPage
    {
        ObservableCollection<Habit> _habits = new();

        public MainPage()
        {
            InitializeComponent();
            SettingsPage.TimesSavedEvent += LoadData;
            LoadData();
        }

        protected override void OnAppearing()
        {
            base.OnAppearing();
            UpdateGreeting();
        }

        void UpdateGreeting()
        {
            var hour = DateTime.Now.Hour;
            if (hour < 12) GreetingLabel.Text = "Доброе утро!";
            else if (hour < 17) GreetingLabel.Text = "Хорошего дня!";
            else if (hour < 22) GreetingLabel.Text = "Добрый вечер!";
            else GreetingLabel.Text = "Пора отдыхать!";
        }

        void LoadData()
        {
            var wake = DataService.GetWakeTime();
            var sleep = DataService.GetSleepTime();
            WakeTimeLabel.Text = $"Встаю: {wake.ToString(@"hh\:mm")}";
            SleepTimeLabel.Text = $"Ложусь: {sleep.ToString(@"hh\:mm")}";

            var list = DataService.LoadHabits();
            var today = DateTime.Now.Date;
            foreach (var h in list)
            {
                h.IsCompletedToday = h.CompletedDates?.Any(d => d.Date == today) ?? false;
            }
            _habits = new ObservableCollection<Habit>(list);
            HabitsCollection.ItemsSource = _habits;
        }

        async void OnAddHabitClicked(object sender, EventArgs e)
        {
            var name = await DisplayPromptAsync("Новая привычка", "Введите название привычки:");
            if (string.IsNullOrWhiteSpace(name)) return;
            var habit = new Habit { Name = name.Trim() };
            _habits.Add(habit);
            DataService.SaveHabits(_habits.ToList());
        }

        async void OnSettingsClicked(object sender, EventArgs e)
        {
            try
            {
                await Shell.Current.GoToAsync("SettingsPage");
            }
            catch (Exception ex)
            {
                await DisplayAlert("Ошибка", $"Не удалось открыть настройки: {ex.Message}", "ОК");
            }
        }

        async void OnShowStatisticsClicked(object sender, EventArgs e)
        {
            try
            {
                await Shell.Current.GoToAsync("StatisticsPage");
            }
            catch (Exception ex)
            {
                await DisplayAlert("Ошибка", $"Не удалось открыть статистику: {ex.Message}", "ОК");
            }
        }

        async void OnRefreshRequested(object sender, EventArgs e)
        {
            RefreshView.IsRefreshing = true;
            await Task.Delay(500);
            LoadData();
            RefreshView.IsRefreshing = false;
        }

        void OnMarkCompleted(object sender, EventArgs e)
        {
            if (sender is SwipeItem swipe)
            {
                var habit = swipe.CommandParameter as Habit ?? swipe.BindingContext as Habit;
                if (habit == null) return;
                var today = DateTime.Now.Date;
                if (!habit.CompletedDates.Contains(today))
                {
                    habit.CompletedDates.Add(today);
                    habit.IsCompletedToday = true;
                    DataService.SaveHabits(_habits.ToList());
                    HabitsCollection.ItemsSource = null;
                    HabitsCollection.ItemsSource = _habits;
                }
            }
        }
    }
}

