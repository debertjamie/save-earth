using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using SaveEarth.Models;
using SaveEarth.Services;

namespace SaveEarth.Views;

public partial class SurveyPage : Page
{
    private sealed record Step(string Number, string Name, Brush CircleBrush, Brush NumberBrush, Brush LabelBrush,
        Visibility LabelVisibility);

    private sealed record AnswerTile(int Index, string Label, string Icon, bool IsSelected);

    private sealed record CategoryRow(string Name, string KgText, GridLength Fill, GridLength Rest);

    private sealed record Tip(string Number, string Text, string SavingText);

    public static readonly DependencyProperty TileColumnsProperty =
        DependencyProperty.Register(nameof(TileColumns), typeof(int), typeof(SurveyPage), new PropertyMetadata(4));

    public int TileColumns
    {
        get => (int)GetValue(TileColumnsProperty);
        set => SetValue(TileColumnsProperty, value);
    }

    private static readonly CultureInfo Indonesian = new("id-ID");

    private readonly Survey _survey;
    private readonly List<Question> _questions;
    private readonly string[] _categories;
    private readonly int?[] _answers;
    private int _index;
    private bool _compact;

    public SurveyPage()
    {
        InitializeComponent();
        _survey = AppState.Current.GetActiveSurvey();
        _questions = _survey.Questions.Where(q => DemoData.Options.ContainsKey(q.QuestionId)).ToList();
        if (_questions.Count == 0)
        {
            _survey = DemoData.Survey;
            _questions = _survey.Questions;
        }
        _categories = _survey.GetCategories();
        _answers = new int?[_questions.Count];

        if (AppState.Current.CurrentUser is null)
        {
            NavService.Go(new LoginPage());
            return;
        }

        ShowQuestion();
    }

    private Question Current => _questions[_index];

    private void ShowQuestion()
    {
        var question = Current;
        var options = DemoData.Options[question.QuestionId];

        ProgressText.Text = $"Pertanyaan {_index + 1} dari {_questions.Count}";
        CategoryText.Text = question.QuestionType;
        SurveyProgress.Maximum = _questions.Count;
        SurveyProgress.Value = _index + 1;
        QuestionText.Text = question.QuestionText;

        TileList.ItemsSource = options
            .Select((option, i) => new AnswerTile(i, option.Label, option.Icon, _answers[_index] == i))
            .ToList();

        BackButton.Visibility = _index == 0 ? Visibility.Hidden : Visibility.Visible;
        NextButton.Content = _index == _questions.Count - 1 ? "Lihat Hasil" : "Lanjut";
        NextButton.IsEnabled = _answers[_index] is not null;

        ShowSteps();
    }

    private void ShowSteps()
    {
        var activeCategory = Array.IndexOf(_categories, Current.QuestionType);
        var forest = (Brush)FindResource("ForestBrush");
        var leaf = (Brush)FindResource("LeafBrush");
        var mint = (Brush)FindResource("MintBrush");
        var muted = (Brush)FindResource("MutedBrush");

        StepList.ItemsSource = _categories
            .Select((name, i) =>
            {
                var active = i == activeCategory;
                var done = i < activeCategory;
                return new Step(
                    (i + 1).ToString(),
                    name,
                    active ? forest : done ? leaf : mint,
                    active || done ? Brushes.White : forest,
                    active ? forest : muted,
                    active || !_compact ? Visibility.Visible : Visibility.Collapsed);
            })
            .ToList();
    }

    private void Tile_Checked(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { DataContext: AnswerTile tile })
        {
            _answers[_index] = tile.Index;
            NextButton.IsEnabled = true;
        }
    }

    private void Back_Click(object sender, RoutedEventArgs e)
    {
        _index--;
        ShowQuestion();
    }

    private void Next_Click(object sender, RoutedEventArgs e)
    {
        if (_index < _questions.Count - 1)
        {
            _index++;
            ShowQuestion();
        }
        else
        {
            ShowResult();
        }
    }

    private async void ShowResult()
    {
        var user = AppState.Current.CurrentUser!;
        var response = new SurveyResponse(_survey.SurveyId, user.UserId);

        for (var i = 0; i < _questions.Count; i++)
        {
            var question = _questions[i];
            var amount = DemoData.Options[question.QuestionId][_answers[i]!.Value].MonthlyAmount;
            var answerId = $"{_survey.SurveyId}:{user.UserId}:{question.QuestionId}";
            response.AddUserAnswer(new UserAnswer(user.UserId, question.QuestionId, answerId,
                amount.ToString(CultureInfo.InvariantCulture)));
        }

        response.Submit();

        var total = response.CalculateTotalEmissions(_questions);
        ShowTotal(total);
        ShowBreakdown();

        QuestionView.Visibility = Visibility.Collapsed;
        ResultView.Visibility = Visibility.Visible;
        SurveySaveNoteText.Text = "Menyimpan hasil survei...";

        var saved = await Task.Run(() => AppState.Current.SaveSurveyResponse(response));
        SurveySaveNoteText.Text = saved
            ? "Hasil survei tersimpan di database."
            : Database.IsAvailable
                ? "Hasil survei gagal disimpan ke database. Periksa koneksi lalu ulangi survei."
                : "Hasil survei belum tersimpan ke database dan akan hilang saat aplikasi ditutup.";
    }

    private void ShowTotal(float total)
    {
        var average = DemoData.IndonesiaMonthlyAverageKg;
        var scale = Math.Max(total, average);

        TotalText.Text = total.ToString("N0", Indonesian);
        SetBar(YouFill, YouRest, total / scale);
        SetBar(AverageFill, AverageRest, average / scale);

        var difference = Math.Abs(total - average) / average * 100;
        CompareText.Text = total <= average
            ? $"Sekitar {difference:0}% di bawah rata-rata. Pertahankan!"
            : $"Sekitar {difference:0}% di atas rata-rata. Coba langkah yang disarankan untuk menurunkannya.";
    }

    private void ShowBreakdown()
    {
        var perCategory = _categories
            .Select(category => (Name: category, Kg: EmissionFor(category)))
            .ToList();
        var largest = Math.Max(perCategory.Max(c => c.Kg), 1f);

        BreakdownList.ItemsSource = perCategory
            .Select(c => new CategoryRow(
                c.Name,
                $"{c.Kg.ToString("N0", Indonesian)} kg",
                new GridLength(c.Kg / largest, GridUnitType.Star),
                new GridLength(1 - c.Kg / largest, GridUnitType.Star)))
            .ToList();

        TipList.ItemsSource = perCategory
            .OrderByDescending(c => c.Kg)
            .Take(3)
            .Select((c, i) => new Tip(
                (i + 1).ToString("00"),
                DemoData.TipFor(c.Name),
                $"Bisa hemat ±{(c.Kg * 0.2f).ToString("N0", Indonesian)} kg CO₂ per bulan"))
            .ToList();
    }

    private float EmissionFor(string category)
    {
        float kg = 0;
        for (var i = 0; i < _questions.Count; i++)
        {
            var question = _questions[i];
            if (question.QuestionType != category) continue;

            var amount = DemoData.Options[question.QuestionId][_answers[i]!.Value].MonthlyAmount;
            kg += amount * question.EmissionFactor;
        }
        return kg;
    }

    private static void SetBar(ColumnDefinition fill, ColumnDefinition rest, float fraction)
    {
        fill.Width = new GridLength(fraction, GridUnitType.Star);
        rest.Width = new GridLength(1 - fraction, GridUnitType.Star);
    }

    private void Retake_Click(object sender, RoutedEventArgs e)
    {
        Array.Clear(_answers);
        _index = 0;
        ResultView.Visibility = Visibility.Collapsed;
        QuestionView.Visibility = Visibility.Visible;
        ShowQuestion();
    }

    private void Dashboard_Click(object sender, RoutedEventArgs e) => NavService.Go(new DashboardPage());

    private void Page_SizeChanged(object sender, SizeChangedEventArgs e)
    {
        _compact = e.NewSize.Width < 900;

        Body.Margin = _compact ? new Thickness(16, 24, 16, 24) : new Thickness(40, 32, 40, 32);
        TileColumns = _compact ? 2 : 4;

        Grid.SetColumn(ResultRight, _compact ? 0 : 1);
        Grid.SetRow(ResultRight, _compact ? 1 : 0);
        Grid.SetColumnSpan(ResultLeft, _compact ? 2 : 1);
        Grid.SetColumnSpan(ResultRight, _compact ? 2 : 1);
        ResultLeft.Margin = _compact ? new Thickness(0) : new Thickness(0, 0, 8, 0);
        ResultRight.Margin = _compact ? new Thickness(0, 0, 0, 16) : new Thickness(8, 0, 0, 16);

        if (_questions.Count > 0 && QuestionView.Visibility == Visibility.Visible)
        {
            ShowSteps();
        }
    }
}
