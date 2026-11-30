using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using SaveEarth.Models;
using SaveEarth.Services;

namespace SaveEarth.Views;

public partial class AdminPage : Page
{
    private sealed record ChartBar(string Month, string ValueText, double BarHeight, Brush BarBrush);

    private sealed record ChallengeRow(string ChallengeId, string Title, string PointsText, string DaysText,
        string Source, Visibility DeleteVisibility);

    public static readonly DependencyProperty ExtraColumnWidthProperty =
        DependencyProperty.Register(nameof(ExtraColumnWidth), typeof(GridLength), typeof(AdminPage),
            new PropertyMetadata(new GridLength(110)));

    public GridLength ExtraColumnWidth
    {
        get => (GridLength)GetValue(ExtraColumnWidthProperty);
        set => SetValue(ExtraColumnWidthProperty, value);
    }

    private static readonly CultureInfo Indonesian = new("id-ID");

    public AdminPage()
    {
        InitializeComponent();

        if (AppState.Current.CurrentUser is null)
        {
            NavService.Go(new LoginPage());
            return;
        }

        if (!AppState.Current.IsCurrentUserAdmin)
        {
            NavService.Go(new DashboardPage());
            return;
        }

        DemoDataBadge.Visibility = Visibility.Collapsed;
        ChallengeNoteText.Text = Database.IsAvailable
            ? "Challenge bawaan tidak bisa dihapus. Challenge baru tersimpan di database."
            : "Challenge bawaan tidak bisa dihapus. Challenge baru hanya tersimpan selama aplikasi terbuka.";
        ShowChallenges();
        LoadSummary();
    }

    private async void LoadSummary()
    {
        var summary = await Task.Run(AppState.Current.GetAdminStats);

        DemoDataBadge.Visibility = summary.IsSample ? Visibility.Visible : Visibility.Collapsed;
        ShowSummary(summary);
        ShowChart(summary);
        ShowSurvey(summary);
    }

    private void ShowSummary(AdminStats summary)
    {
        UserCountText.Text = summary.UserCount.ToString("N0", Indonesian);
        TotalEmissionText.Text = summary.EmissionThisMonth.ToString("N0", Indonesian);
        var avg = summary.UserCount > 0 ? summary.EmissionThisMonth / summary.UserCount : 0f;
        AverageText.Text = avg.ToString("0.#", Indonesian);
    }

    private void ShowChart(AdminStats summary)
    {
        IReadOnlyList<MonthlyEmission> months = summary.MonthlyEmissions.Count > 0
            ? summary.MonthlyEmissions
            : [new MonthlyEmission(DateTime.Today.ToString("MMM", Indonesian), 0f)];
        var highest = Math.Max(months.Max(m => m.Kg), 1f);
        var leaf = (Brush)FindResource("LeafBrush");
        var mint = new SolidColorBrush(Color.FromRgb(0xB9, 0xDE, 0xC6));

        ChartList.ItemsSource = months
            .Select((m, i) => new ChartBar(
                m.Month,
                m.Kg.ToString("N0", Indonesian),
                m.Kg / highest * 140,
                i == months.Count - 1 ? leaf : mint))
            .ToList();
    }

    private void ShowSurvey(AdminStats summary)
    {
        var survey = AppState.Current.GetActiveSurvey();

        SurveyTitleText.Text = survey.Title;
        SurveyStatusText.Text = survey.Status == SurveyStatus.Published ? "Aktif" : survey.Status.ToString();
        SurveyInfoText.Text = $"{survey.Questions.Count} pertanyaan · {survey.Description}";
        SurveyResponseText.Text = $"{summary.SurveyResponseCount.ToString("N0", Indonesian)} pengguna sudah mengisi";
        CategoryList.ItemsSource = survey.GetCategories();
    }

    private void ShowChallenges()
    {
        var rows = AppState.Current.GetChallenges()
            .Select(c =>
            {
                var builtIn = ChallengeCatalog.IsBuiltIn(c.ChallengeId);
                return new ChallengeRow(
                    c.ChallengeId,
                    c.Title,
                    $"{c.RewardPoints} poin",
                    $"{c.TargetDays} hari",
                    builtIn ? "Bawaan" : "Baru",
                    builtIn ? Visibility.Hidden : Visibility.Visible);
            })
            .ToList();

        ChallengeTable.ItemsSource = rows;
        ChallengeCountText.Text = rows.Count.ToString();
    }

    private void ShowForm_Click(object sender, RoutedEventArgs e)
    {
        AddForm.Visibility = Visibility.Visible;
        TitleBox.Focus();
    }

    private void CancelForm_Click(object sender, RoutedEventArgs e) => CloseForm();

    private async void Save_Click(object sender, RoutedEventArgs e)
    {
        var title = TitleBox.Text.Trim();
        var description = DescriptionBox.Text.Trim();

        if (title.Length == 0 || description.Length == 0)
        {
            ShowFormError("Judul dan deskripsi wajib diisi.");
            return;
        }

        if (!int.TryParse(PointsBox.Text.Trim(), out var points) || points < 0)
        {
            ShowFormError("Poin harus berupa angka 0 atau lebih.");
            return;
        }

        if (!int.TryParse(DaysBox.Text.Trim(), out var days) || days < 1)
        {
            ShowFormError("Durasi minimal 1 hari.");
            return;
        }

        var button = (Button)sender;
        button.IsEnabled = false;
        var added = await Task.Run(() => AppState.Current.AddChallenge(title, description, points, days));
        button.IsEnabled = true;

        if (added is null)
        {
            ShowFormError("Challenge gagal disimpan ke database. Periksa koneksi lalu coba lagi.");
            return;
        }

        CloseForm();
        ShowChallenges();
    }

    private async void Delete_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: string challengeId } button)
        {
            button.IsEnabled = false;
            if (!await Task.Run(() => AppState.Current.DeleteChallenge(challengeId)))
            {
                button.IsEnabled = true;
                ChallengeNoteText.Text = "Challenge gagal dihapus dari database. Periksa koneksi lalu coba lagi.";
                return;
            }

            ShowChallenges();
        }
    }

    private void ShowFormError(string message)
    {
        FormError.Text = message;
        FormError.Visibility = Visibility.Visible;
    }

    private void CloseForm()
    {
        TitleBox.Clear();
        DescriptionBox.Clear();
        PointsBox.Clear();
        DaysBox.Clear();
        FormError.Visibility = Visibility.Collapsed;
        AddForm.Visibility = Visibility.Collapsed;
    }

    private void Page_SizeChanged(object sender, SizeChangedEventArgs e)
    {
        var compact = e.NewSize.Width < 900;

        Body.Margin = compact ? new Thickness(16, 24, 16, 24) : new Thickness(40, 32, 40, 32);
        StatsGrid.Columns = compact ? 2 : 4;
        ExtraColumnWidth = compact ? new GridLength(0) : new GridLength(110);

        Grid.SetColumn(SurveyCard, compact ? 0 : 1);
        Grid.SetRow(SurveyCard, compact ? 1 : 0);
        Grid.SetColumnSpan(ChartCard, compact ? 2 : 1);
        Grid.SetColumnSpan(SurveyCard, compact ? 2 : 1);
        ChartCard.Margin = compact ? new Thickness(0, 0, 0, 16) : new Thickness(0, 0, 8, 16);
        SurveyCard.Margin = compact ? new Thickness(0, 0, 0, 16) : new Thickness(8, 0, 0, 16);
    }
}
