using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using SaveEarth.Services;

namespace SaveEarth.Views;

public partial class DashboardPage : Page
{
    private sealed record Recommendation(string Number, string Text);

    private static readonly CultureInfo Indonesian = new("id-ID");

    private int _lastUsAqi;

    public DashboardPage()
    {
        InitializeComponent();
        LoadDashboard();
    }

    private void LoadDashboard()
    {
        var user = AppState.Current.CurrentUser;
        if (user is null)
        {
            NavService.Go(new LoginPage());
            return;
        }

        GreetingText.Text = $"Halo, {user.Name}";
        DateText.Text = DateTime.Today.ToString("dddd, d MMMM yyyy", Indonesian);

        var emission = AppState.Current.GetTodayEmission();
        EmissionText.Text = emission.ToString("0.##", Indonesian);
        PointsText.Text = AppState.Current.GetCurrentPoints().ToString("N0", Indonesian);
        ActiveChallengesText.Text = user.Challenges.Count(c => !c.IsCompleted).ToString();

        var today = AppState.Current.GetOrCreateTodayTracking();
        TodayActivityText.Text = string.IsNullOrWhiteSpace(today.ActivityType)
            ? "Belum ada aktivitas hari ini"
            : ActivityText.Describe(today.ActivityType, today.ActivityValue);

        ShowRecommendations(emission);
    }

    private void ShowRecommendations(float emission)
    {
        var suggestions = new RecommendationEngine().GetSuggestions(emission, _lastUsAqi);

        RecommendationList.ItemsSource = suggestions
            .Take(4)
            .Select((text, i) => new Recommendation((i + 1).ToString("00"), text))
            .ToList();
    }

    private async void AirQuality_Click(object sender, RoutedEventArgs e)
    {
        var cityName = CityBox.Text.Trim();
        if (cityName.Length == 0)
        {
            ShowAirStatus("Masukkan nama kota terlebih dahulu.");
            return;
        }

        AirQualityButton.IsEnabled = false;
        ShowAirStatus("Mencari kota...");

        var city = await AirQualityService.FindCityAsync(cityName);
        if (city is null)
        {
            ShowAirStatus(AirQualityService.LastError is null
                ? "Kota tidak ditemukan. Coba nama kota lain."
                : "Gagal terhubung ke layanan kualitas udara. Periksa koneksi internet.");
            AirQualityButton.IsEnabled = true;
            return;
        }

        ShowAirStatus("Mengambil data kualitas udara...");

        var air = await AirQualityService.GetAirQualityAsync(city.Value.Lat, city.Value.Lon);
        AirQualityButton.IsEnabled = true;

        if (air is null)
        {
            ShowAirStatus("Data kualitas udara belum bisa diambil. Coba lagi nanti.");
            return;
        }

        CityText.Text = city.Value.City;
        AqiText.Text = air.UsAqi.ToString();
        AqiCategoryText.Text = AirQualityService.Categorize(air.UsAqi);
        AqiBadge.Background = (Brush)FindResource(air.UsAqi switch
        {
            <= 50 => "GoodBrush",
            <= 100 => "WarnBrush",
            _ => "BadBrush"
        });
        Pm25Text.Text = $"PM2.5: {air.Pm25.ToString("0.#", Indonesian)} µg/m³";

        AirStatusText.Visibility = Visibility.Collapsed;
        AirResult.Visibility = Visibility.Visible;

        _lastUsAqi = air.UsAqi;
        ShowRecommendations(AppState.Current.GetTodayEmission());
    }

    private void ShowAirStatus(string message)
    {
        AirStatusText.Text = message;
        AirStatusText.Visibility = Visibility.Visible;
        AirResult.Visibility = Visibility.Collapsed;
    }

    private void CityBox_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            AirQuality_Click(sender, e);
        }
    }

    private void Track_Click(object sender, RoutedEventArgs e) => NavService.Go(new DailyTrackerPage());

    private void Page_SizeChanged(object sender, SizeChangedEventArgs e)
    {
        var compact = e.NewSize.Width < 900;

        Body.Margin = compact ? new Thickness(16, 24, 16, 24) : new Thickness(40, 32, 40, 32);
        StatsGrid.Columns = compact ? 2 : 4;

        Grid.SetColumn(RecommendationCard, compact ? 0 : 1);
        Grid.SetRow(RecommendationCard, compact ? 1 : 0);
        Grid.SetColumnSpan(AirCard, compact ? 2 : 1);
        Grid.SetColumnSpan(RecommendationCard, compact ? 2 : 1);
        AirCard.Margin = compact ? new Thickness(0, 0, 0, 16) : new Thickness(0, 0, 8, 16);
        RecommendationCard.Margin = compact ? new Thickness(0, 0, 0, 16) : new Thickness(8, 0, 0, 16);
    }
}
