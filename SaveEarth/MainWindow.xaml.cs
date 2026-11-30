using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using SaveEarth.Services;
using SaveEarth.Views;

namespace SaveEarth;

public partial class MainWindow : Window
{
    private const double CompactWidth = 1000;

    public MainWindow()
    {
        InitializeComponent();
        FitToScreen();
        Navigate(new WelcomePage());
    }

    private void FitToScreen()
    {
        var screen = SystemParameters.WorkArea;
        Width = Math.Min(Width, screen.Width - 40);
        Height = Math.Min(Height, screen.Height - 40);
        MinHeight = Math.Min(MinHeight, Height);

        WindowStartupLocation = WindowStartupLocation.Manual;
        Left = screen.Left + (screen.Width - Width) / 2;
        Top = screen.Top + (screen.Height - Height) / 2;
    }

    public void Navigate(Page page)
    {
        var loggedIn = AppState.Current.CurrentUser is not null;
        var isAuthPage = page is WelcomePage or LoginPage;
        Sidebar.Visibility = loggedIn && !isAuthPage ? Visibility.Visible : Visibility.Collapsed;

        var showAdmin = AppState.Current.IsCurrentUserAdmin;
        AdminSeparator.Visibility = showAdmin ? Visibility.Visible : Visibility.Collapsed;
        AdminItem.Visibility = showAdmin ? Visibility.Visible : Visibility.Collapsed;

        DashboardItem.IsChecked = page is DashboardPage;
        TrackerItem.IsChecked = page is DailyTrackerPage;
        ChallengesItem.IsChecked = page is ChallengesPage;
        SurveyItem.IsChecked = page is SurveyPage;
        AdminItem.IsChecked = page is AdminPage;

        ModeText.Text = Database.IsAvailable ? "Mode: Database" : "Mode: Offline";
        ModeDot.Fill = (Brush)FindResource(Database.IsAvailable ? "LimeBrush" : "WarnBrush");

        MainFrame.Navigate(page);
    }

    private void Window_SizeChanged(object sender, SizeChangedEventArgs e)
    {
        var compact = e.NewSize.Width < CompactWidth;

        Sidebar.Width = compact ? 76 : 248;
        BrandText.Visibility = compact ? Visibility.Collapsed : Visibility.Visible;
        ModeText.Visibility = compact ? Visibility.Collapsed : Visibility.Visible;

        foreach (var item in new[] { DashboardItem, TrackerItem, ChallengesItem, SurveyItem, AdminItem, LogoutItem })
        {
            item.Content = compact ? null : item.ToolTip;
        }
    }

    private void Dashboard_Click(object sender, RoutedEventArgs e) => NavService.Go(new DashboardPage());

    private void Tracker_Click(object sender, RoutedEventArgs e) => NavService.Go(new DailyTrackerPage());

    private void Challenges_Click(object sender, RoutedEventArgs e) => NavService.Go(new ChallengesPage());

    private void Survey_Click(object sender, RoutedEventArgs e) => NavService.Go(new SurveyPage());

    private void Admin_Click(object sender, RoutedEventArgs e) => NavService.Go(new AdminPage());

    private void Logout_Click(object sender, RoutedEventArgs e)
    {
        LogoutItem.IsChecked = false;
        AppState.Current.Logout();
        NavService.Go(new WelcomePage());
    }
}
