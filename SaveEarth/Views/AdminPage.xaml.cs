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
    private static readonly Admin Admin = new("demo-admin");

    public AdminPage()
    {
        InitializeComponent();

        if (AppState.Current.CurrentUser is null)
        {
            NavService.Go(new LoginPage());
            return;
        }

        ShowSummary();
        ShowChart();
        ShowSurvey();
        ShowChallenges();
    }

    private void ShowSummary()
    {
        var thisMonth = DemoData.EmissionPerMonth[^1].Kg;

        UserCountText.Text = DemoData.UserCount.ToString("N0", Indonesian);
        TotalEmissionText.Text = thisMonth.ToString("N0", Indonesian);
        AverageText.Text = (thisMonth / DemoData.UserCount).ToString("0.#", Indonesian);
    }

    private void ShowChart()
    {
        var months = DemoData.EmissionPerMonth;
        var highest = months.Max(m => m.Kg);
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

    private void ShowSurvey()
    {
        var survey = DemoData.Survey;

        SurveyTitleText.Text = survey.Title;
        SurveyStatusText.Text = survey.Status == SurveyStatus.Published ? "Aktif" : survey.Status.ToString();
        SurveyInfoText.Text = $"{survey.Questions.Count} pertanyaan · {survey.Description}";
        CategoryList.ItemsSource = DemoData.Categories;
    }

    private void ShowChallenges()
    {
        var builtIn = AppState.Current.GetChallenges()
            .Select(c => new ChallengeRow(c.ChallengeId, c.Title, $"{c.RewardPoints} poin", $"{c.TargetDays} hari",
                "Bawaan", Visibility.Hidden));

        var added = Admin.Challenges
            .Select(c => new ChallengeRow(c.ChallengeId, c.Title, $"{c.RewardPoints} poin", $"{c.TargetDays} hari",
                "Baru", Visibility.Visible));

        var rows = builtIn.Concat(added).ToList();
        ChallengeTable.ItemsSource = rows;
        ChallengeCountText.Text = rows.Count.ToString();
    }

    private void ShowForm_Click(object sender, RoutedEventArgs e)
    {
        AddForm.Visibility = Visibility.Visible;
        TitleBox.Focus();
    }

    private void CancelForm_Click(object sender, RoutedEventArgs e) => CloseForm();

    private void Save_Click(object sender, RoutedEventArgs e)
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

        var challenge = Admin.CreateChallenge(title, description, DateTime.Today, DateTime.Today.AddDays(days));
        challenge.UpdateRewardPoints(points);

        CloseForm();
        ShowChallenges();
    }

    private void Delete_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: string challengeId })
        {
            Admin.Challenges.RemoveAll(c => c.ChallengeId == challengeId);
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
