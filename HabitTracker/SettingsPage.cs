using System;
using System.Linq;
using System.Collections.Generic;
using HabitTracker.Services;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Storage;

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

            wakeHourPicker = new Picker { Title = "Часы" };
            wakeMinutePicker = new Picker { Title = "Минуты" };
            sleepHourPicker = new Picker { Title = "Часы" };
            sleepMinutePicker = new Picker { Title = "Минуты" };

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

            saveTimesButton = new Button { Text = "Сохранить время" };
            saveTimesButton.Clicked += async (s, e) =>
            {
                var wakeToSave = selectedWake ?? DataService.GetWakeTime();
                var sleepToSave = selectedSleep ?? DataService.GetSleepTime();
                DataService.SetWakeTime(wakeToSave);
                DataService.SetSleepTime(sleepToSave);
                TimesSavedEvent?.Invoke();
                await DisplayAlert("Сохранено", "Время сохранено", "ОК");
            };

            showMonthlyButton = new Button { Text = "Показать прогресс за месяц" };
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

            backupButton = new Button { Text = "Сделать резервную копию" };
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

            Content = new ScrollView
            {
                Content = new VerticalStackLayout
                {
                    Padding = 12,
                    Spacing = 12,
                    HorizontalOptions = LayoutOptions.Center,
                    VerticalOptions = LayoutOptions.Center,
                    Children =
                    {
                        new Label { Text = "Выбор темы", HorizontalOptions = LayoutOptions.Center },
                        new HorizontalStackLayout { HorizontalOptions = LayoutOptions.Center, Spacing = 8, Children = { new Label { Text = "Белая", VerticalTextAlignment = TextAlignment.Center }, darkSwitch, new Label { Text = "Темная", VerticalTextAlignment = TextAlignment.Center } } },

                        new Label { Text = "Время подъема", HorizontalOptions = LayoutOptions.Center },
                        new HorizontalStackLayout
                        {
                            HorizontalOptions = LayoutOptions.Center,
                            Spacing = 6,
                            Children =
                            {
                                wakeHourPicker,
                                new Label { Text = ":", VerticalTextAlignment = TextAlignment.Center },
                                wakeMinutePicker
                            }
                        },

                        new Label { Text = "Время отхода ко сну", HorizontalOptions = LayoutOptions.Center },
                        new HorizontalStackLayout
                        {
                            HorizontalOptions = LayoutOptions.Center,
                            Spacing = 6,
                            Children =
                            {
                                sleepHourPicker,
                                new Label { Text = ":", VerticalTextAlignment = TextAlignment.Center },
                                sleepMinutePicker
                            }
                        },

                        new HorizontalStackLayout { HorizontalOptions = LayoutOptions.Center, Children = { saveTimesButton } },
                        new HorizontalStackLayout { HorizontalOptions = LayoutOptions.Center, Children = { showMonthlyButton } },
                        new HorizontalStackLayout { HorizontalOptions = LayoutOptions.Center, Children = { backupButton } }
                    }
                }
            };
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
