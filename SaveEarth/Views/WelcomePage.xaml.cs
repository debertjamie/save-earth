using System.Windows;
using System.Windows.Controls;
using SaveEarth.Services;

namespace SaveEarth.Views;

public partial class WelcomePage : Page
{
    private sealed record Feature(string Icon, string Text);

    public WelcomePage()
    {
        InitializeComponent();

        FeatureList.ItemsSource = new[]
        {
            new Feature("", "Catat aktivitas harian"),
            new Feature("", "Lihat emisi CO₂ dan rekomendasi"),
            new Feature("", "Ikuti challenge berhadiah poin"),
        };

        ModeStatusText.Text = Database.IsAvailable ? "Mode: Database" : "Mode: Offline (data tidak tersimpan)";
    }

    private void Page_SizeChanged(object sender, SizeChangedEventArgs e)
    {
        var compact = e.NewSize.Width < 900;

        Grid.SetRowSpan(Hero, compact ? 1 : 2);
        Grid.SetColumnSpan(Hero, compact ? 2 : 1);
        Grid.SetRow(Side, compact ? 1 : 0);
        Grid.SetColumn(Side, compact ? 0 : 1);
        Grid.SetRowSpan(Side, compact ? 1 : 2);
        Grid.SetColumnSpan(Side, compact ? 2 : 1);

        HeroRow.Height = compact ? new GridLength(260) : new GridLength(1, GridUnitType.Star);
        Root.RowDefinitions[1].Height = compact ? new GridLength(1, GridUnitType.Star) : GridLength.Auto;
        Tagline.FontSize = compact ? 28 : 38;
    }

    private void Start_Click(object sender, RoutedEventArgs e) => NavService.Go(new LoginPage(registerMode: true));

    private void Login_Click(object sender, RoutedEventArgs e) => NavService.Go(new LoginPage());
}
