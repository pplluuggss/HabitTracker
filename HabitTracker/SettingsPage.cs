using System;
using System.Linq;
using System.Collections.Generic;
using HabitTracker.Services;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Storage;
using Microsoft.Maui.Devices;

namespace HabitTracker
{
    public class SettingsPage : ContentPage
    {
        public static event Action TimesSavedEvent;
        Switch darkSwitch;
        Picker wakeHourPicker;
        Picker wakeMinutePicker;
        Picker sleepHourPicker;
        Picker sleepMinutePicker;
        TimeSpan? selectedWake;
        TimeSpan? selectedSleep;
        Button showMonthlyButton;
        Button backupButton;
        Button saveTimesButton;

        public SettingsPage()
        {
            Title = "Настройки";

            darkSwitch = new Switch();
            darkSwitch.IsToggled = Preferences.Get("UseDarkTheme", true);
            darkSwitch.Toggled += (s, e) =>
            {
                Preferences.Set("UseDarkTheme", darkSwitch.IsToggled);
                Application.Current.UserAppTheme = darkSwitch.IsToggled ? AppTheme.Dark : AppTheme.Light;
            };

            // set fixed widths so controls can be centered nicely
            wakeHourPicker = new Picker { Title = "Часы", WidthRequest = 80, HorizontalOptions = LayoutOptions.Center };
            wakeMinutePicker = new Picker { Title = "Минуты", WidthRequest = 80, HorizontalOptions = LayoutOptions.Center };
            sleepHourPicker = new Picker { Title = "Часы", WidthRequest = 80, HorizontalOptions = LayoutOptions.Center };
            sleepMinutePicker = new Picker { Title = "Минуты", WidthRequest = 80, HorizontalOptions = LayoutOptions.Center };

            for (int h = 0; h < 24; h++)
            {
                var s = h.ToString("D2");
                wakeHourPicker.Items.Add(s);
                sleepHourPicker.Items.Add(s);
            }
            for (int m = 0; m < 60; m += 1)
            {
                var s = m.ToString("D2");
                wakeMinutePicker.Items.Add(s);
                sleepMinutePicker.Items.Add(s);
            }

            void WakeChanged(object sender, EventArgs e)
            {
                if (wakeHourPicker.SelectedIndex >= 0 && wakeMinutePicker.SelectedIndex >= 0)
                {
                    selectedWake = new TimeSpan(wakeHourPicker.SelectedIndex, wakeMinutePicker.SelectedIndex, 0);
                }
            }

            void SleepChanged(object sender, EventArgs e)
            {
                if (sleepHourPicker.SelectedIndex >= 0 && sleepMinutePicker.SelectedIndex >= 0)
                {
                    selectedSleep = new TimeSpan(sleepHourPicker.SelectedIndex, sleepMinutePicker.SelectedIndex, 0);
                }
            }

            wakeHourPicker.SelectedIndexChanged += WakeChanged;
            wakeMinutePicker.SelectedIndexChanged += WakeChanged;
            sleepHourPicker.SelectedIndexChanged += SleepChanged;
            sleepMinutePicker.SelectedIndexChanged += SleepChanged;

            saveTimesButton = new Button { Text = "Сохранить время", WidthRequest = 220, HorizontalOptions = LayoutOptions.Center };
            saveTimesButton.Clicked += async (s, e) =>
            {
                var wakeToSave = selectedWake ?? DataService.GetWakeTime();
                var sleepToSave = selectedSleep ?? DataService.GetSleepTime();
                DataService.SetWakeTime(wakeToSave);
                DataService.SetSleepTime(sleepToSave);
                TimesSavedEvent?.Invoke();
                await DisplayAlert("Сохранено", "Время сохранено", "ОК");
            };

            showMonthlyButton = new Button { Text = "Показать прогресс за месяц", WidthRequest = 220, HorizontalOptions = LayoutOptions.Center };
            showMonthlyButton.Clicked += async (s, e) =>
            {
                var habits = DataService.LoadHabits();
                var today = DateTime.Now.Date;
                var from = today.AddDays(-29);
                var totalCompletions = 0;
                var perHabit = new List<string>();
                foreach (var h in habits)
                {
                    var count = h.CompletedDates?.Count(d => d.Date >= from && d.Date <= today) ?? 0;
                    totalCompletions += count;
                    perHabit.Add($"{h.Name}: {count}");
                }
                var avgPerDay = Math.Round((double)totalCompletions / 30.0, 2);
                var message = $"Всего выполнений за 30 дней: {totalCompletions}\nСреднее в день: {avgPerDay}\n\nПо привычкам:\n{string.Join("\n", perHabit)}";
                await DisplayAlert("Прогресс за месяц", message, "ОК");
            };

            backupButton = new Button { Text = "Сделать резервную копию", WidthRequest = 220, HorizontalOptions = LayoutOptions.Center };
            backupButton.Clicked += async (s, e) =>
            {
                var path = DataService.CreateBackup();
                if (!string.IsNullOrEmpty(path))
                {
                    await DisplayAlert("Резервная копия", $"Резервная копия сохранена: {path}", "ОК");
                }
                else
                {
                    await DisplayAlert("Ошибка", "Не удалось создать резервную копию.", "ОК");
                }
            };

            // build layout programmatically so we can assign Grid attached properties
            var contentLayout = new VerticalStackLayout
            {
                Padding = 12,
                Spacing = 12,
                HorizontalOptions = LayoutOptions.Center,
                VerticalOptions = LayoutOptions.Center,
                WidthRequest = 320
            };

            contentLayout.Children.Add(new Label { Text = "Выбор темы", HorizontalOptions = LayoutOptions.Center });
            contentLayout.Children.Add(new HorizontalStackLayout { HorizontalOptions = LayoutOptions.Center, Spacing = 8, Children = { new Label { Text = "Белая", VerticalTextAlignment = TextAlignment.Center }, darkSwitch, new Label { Text = "Темная", VerticalTextAlignment = TextAlignment.Center } } });

            contentLayout.Children.Add(new Label { Text = "Время подъема", HorizontalOptions = LayoutOptions.Center });
            var wakeGrid = new Grid { HorizontalOptions = LayoutOptions.Center };
            wakeGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            wakeGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            wakeGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            wakeGrid.Children.Add(wakeHourPicker);
            var colon1 = new Label { Text = ":", VerticalTextAlignment = TextAlignment.Center, HorizontalOptions = LayoutOptions.Center };
            wakeGrid.Children.Add(colon1);
            wakeGrid.Children.Add(wakeMinutePicker);
            Grid.SetColumn(wakeHourPicker, 0);
            Grid.SetColumn(colon1, 1);
            Grid.SetColumn(wakeMinutePicker, 2);
            contentLayout.Children.Add(wakeGrid);

            contentLayout.Children.Add(new Label { Text = "Время отхода ко сну", HorizontalOptions = LayoutOptions.Center });
            var sleepGrid = new Grid { HorizontalOptions = LayoutOptions.Center };
            sleepGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            sleepGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            sleepGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            sleepGrid.Children.Add(sleepHourPicker);
            var colon2 = new Label { Text = ":", VerticalTextAlignment = TextAlignment.Center, HorizontalOptions = LayoutOptions.Center };
            sleepGrid.Children.Add(colon2);
            sleepGrid.Children.Add(sleepMinutePicker);
            Grid.SetColumn(sleepHourPicker, 0);
            Grid.SetColumn(colon2, 1);
            Grid.SetColumn(sleepMinutePicker, 2);
            contentLayout.Children.Add(sleepGrid);

            contentLayout.Children.Add(new HorizontalStackLayout { HorizontalOptions = LayoutOptions.Center, Children = { saveTimesButton } });
            contentLayout.Children.Add(new HorizontalStackLayout { HorizontalOptions = LayoutOptions.Center, Children = { showMonthlyButton } });
            contentLayout.Children.Add(new HorizontalStackLayout { HorizontalOptions = LayoutOptions.Center, Children = { backupButton } });

            // wrap contentLayout in a Grid with three columns so it stays centered inside the ScrollView
            var outerGrid = new Grid
            {
                HorizontalOptions = LayoutOptions.FillAndExpand,
                ColumnDefinitions =
                {
                    new ColumnDefinition { Width = GridLength.Star },
                    new ColumnDefinition { Width = GridLength.Auto },
                    new ColumnDefinition { Width = GridLength.Star }
                }
            };

            // ensure outerGrid fills the screen width so center column is actually centered inside ScrollView
            try
            {
                var displayWidth = DeviceDisplay.MainDisplayInfo.Width / DeviceDisplay.MainDisplayInfo.Density;
                outerGrid.WidthRequest = displayWidth;
            }
            catch
            {
                // ignore if DeviceDisplay is not available at construction time
            }

            outerGrid.Children.Add(contentLayout);
            Grid.SetColumn(contentLayout, 1);
            Content = new ScrollView { Content = outerGrid, HorizontalOptions = LayoutOptions.FillAndExpand };
        }

        protected override void OnAppearing()
        {
            base.OnAppearing();
            darkSwitch.IsToggled = Preferences.Get("UseDarkTheme", false);
            var wake = DataService.GetWakeTime();
            var sleep = DataService.GetSleepTime();
            if (wakeHourPicker.Items.Count > 0) wakeHourPicker.SelectedIndex = wake.Hours;
            if (wakeMinutePicker.Items.Count > 0) wakeMinutePicker.SelectedIndex = wake.Minutes;
            if (sleepHourPicker.Items.Count > 0) sleepHourPicker.SelectedIndex = sleep.Hours;
            if (sleepMinutePicker.Items.Count > 0) sleepMinutePicker.SelectedIndex = sleep.Minutes;
        }
    }
}
