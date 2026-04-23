using Microsoft.Extensions.DependencyInjection;
using Microsoft.Maui.Storage;

namespace HabitTracker
{
    public partial class App : Application
    {
        public App()
        {
            InitializeComponent();
            var useDark = Preferences.Get("UseDarkTheme", true);
            Application.Current.UserAppTheme = useDark ? AppTheme.Dark : AppTheme.Light;
        }

        protected override Window CreateWindow(IActivationState? activationState)
        {
            return new Window(new AppShell());
        }
    }
}