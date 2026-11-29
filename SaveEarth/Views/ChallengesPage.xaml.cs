using System.Windows;
using System.Windows.Controls;
using SaveEarth.Services;

namespace SaveEarth.Views;

public partial class ChallengesPage : Page
{
    private sealed record ChallengeCard(
        string ChallengeId,
        string Icon,
        string Title,
        string Description,
        string PointsText,
        string DurationText,
        bool CanJoin,
        string ButtonText,
        float Progress,
        string ProgressText,
        Visibility ProgressVisibility);

    public static readonly DependencyProperty CardColumnsProperty =
        DependencyProperty.Register(nameof(CardColumns), typeof(int), typeof(ChallengesPage), new PropertyMetadata(2));

    public int CardColumns
    {
        get => (int)GetValue(CardColumnsProperty);
        set => SetValue(CardColumnsProperty, value);
    }

    public ChallengesPage()
    {
        InitializeComponent();

        if (AppState.Current.CurrentUser is null)
        {
            NavService.Go(new LoginPage());
            return;
        }

        Refresh();
    }

    private void Refresh()
    {
        if (!IsInitialized) return;

        var user = AppState.Current.CurrentUser;
        if (user is null) return;

        var running = user.Challenges
            .Where(c => !c.IsCompleted)
            .ToDictionary(c => c.ChallengeId);

        var cards = AppState.Current.GetChallenges()
            .Where(c => AllTab.IsChecked == true || running.ContainsKey(c.ChallengeId))
            .Select(c =>
            {
                var joined = running.TryGetValue(c.ChallengeId, out var userChallenge);
                var progress = userChallenge?.Progress ?? 0f;

                return new ChallengeCard(
                    c.ChallengeId,
                    IconFor(c.ChallengeId),
                    c.Title,
                    c.Description,
                    $"+{c.RewardPoints} poin",
                    $"{c.TargetDays} hari",
                    !joined,
                    joined ? "Sedang diikuti" : "Ikuti",
                    progress,
                    $"{progress:0}%",
                    joined ? Visibility.Visible : Visibility.Collapsed);
            })
            .ToList();

        ChallengeList.ItemsSource = cards;
        EmptyText.Visibility = cards.Count == 0 ? Visibility.Visible : Visibility.Collapsed;

        PointsText.Text = AppState.Current.GetCurrentPoints().ToString("N0");
        JoinedText.Text = running.Count == 0
            ? "Belum ada challenge yang diikuti."
            : $"{running.Count} challenge sedang diikuti.";
    }

    private static string IconFor(string challengeId) => challengeId switch
    {
        "public-transport" => "",
        "lights-off" => "",
        "short-showers" => "",
        _ => ""
    };

    private void Filter_Checked(object sender, RoutedEventArgs e) => Refresh();

    private void Join_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: string challengeId })
        {
            AppState.Current.JoinChallenge(challengeId);
            Refresh();
        }
    }

    private void Page_SizeChanged(object sender, SizeChangedEventArgs e)
    {
        var compact = e.NewSize.Width < 900;

        Body.Margin = compact ? new Thickness(16, 24, 16, 24) : new Thickness(40, 32, 40, 32);
        CardColumns = e.NewSize.Width < 560 ? 1 : e.NewSize.Width > 1300 ? 3 : 2;

        SideColumn.Width = compact ? new GridLength(0) : new GridLength(300);
        Grid.SetColumn(PointsCard, compact ? 0 : 1);
        Grid.SetRow(PointsCard, compact ? 1 : 0);
        PointsCard.Margin = compact ? new Thickness(0, 0, 0, 16) : new Thickness(16, 0, 0, 16);
    }
}
