using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using SaveEarth.Models;
using SaveEarth.Services;

namespace SaveEarth.Views;

public partial class DailyTrackerPage : Page
{
    private static readonly CultureInfo Indonesian = new("id-ID");

    private string SelectedActivity =>
        FlyingOption.IsChecked == true ? "flying" :
        ElectricityOption.IsChecked == true ? "electricity" :
        "driving";

    public DailyTrackerPage()
    {
        InitializeComponent();

        if (AppState.Current.CurrentUser is null)
        {
            NavService.Go(new LoginPage());
            return;
        }

        UpdateActivityFields();
        ShowToday(AppState.Current.GetOrCreateTodayTracking());
    }

    private void Activity_Checked(object sender, RoutedEventArgs e) => UpdateActivityFields();

    private void UpdateActivityFields()
    {
        if (!IsInitialized) return;

        var activity = SelectedActivity;
        ValueLabel.Text = activity == "electricity" ? "Pemakaian listrik" : "Jarak tempuh";
        UnitText.Text = EmissionActivityFactory.Create(activity, 0).Unit;
        TipText.Text = activity switch
        {
            "flying" => "Untuk jarak dekat, kereta biasanya menghasilkan emisi jauh lebih kecil daripada pesawat.",
            "electricity" => "Cabut charger dan matikan peralatan yang tidak dipakai. Mode standby tetap memakai listrik.",
            _ => "Gabungkan beberapa keperluan dalam satu perjalanan, atau coba transportasi umum."
        };
    }

    private async void Submit_Click(object sender, RoutedEventArgs e)
    {
        ErrorText.Visibility = Visibility.Collapsed;

        var input = ValueBox.Text.Trim().Replace(',', '.');
        if (!float.TryParse(input, NumberStyles.Float, CultureInfo.InvariantCulture, out var value) || value < 0f)
        {
            ErrorText.Text = "Masukkan angka yang valid, misalnya 15 atau 2,5.";
            ErrorText.Visibility = Visibility.Visible;
            return;
        }

        var button = (Button)sender;
        button.IsEnabled = false;

        try
        {
            var tracking = AppState.Current.GetOrCreateTodayTracking();
            tracking.EditLog(SelectedActivity, value, NotesBox.Text.Trim());
            new EmissionCalculator().CalculateDailyEmission(tracking);
            await Task.Run(() => AppState.Current.SaveDailyTracking(tracking));

            ShowToday(tracking);
            ValueBox.Clear();
            NotesBox.Clear();
        }
        catch (ArgumentException)
        {
            ErrorText.Text = "Aktivitas belum bisa dicatat. Periksa kembali isian kamu.";
            ErrorText.Visibility = Visibility.Visible;
        }
        finally
        {
            button.IsEnabled = true;
        }
    }

    private void ShowToday(DailyTracking tracking)
    {
        ResultText.Text = tracking.DailyEmission.ToString("0.##", Indonesian);

        var hasActivity = !string.IsNullOrWhiteSpace(tracking.ActivityType);
        LoggedRow.Visibility = hasActivity ? Visibility.Visible : Visibility.Collapsed;
        EmptyText.Visibility = hasActivity ? Visibility.Collapsed : Visibility.Visible;
        if (!hasActivity) return;

        LoggedIcon.Text = ActivityText.Icon(tracking.ActivityType);
        LoggedText.Text = EmissionActivityFactory.Create(tracking.ActivityType, tracking.ActivityValue).Describe();
        LoggedNotes.Text = tracking.Notes;
        LoggedNotes.Visibility = string.IsNullOrWhiteSpace(tracking.Notes) ? Visibility.Collapsed : Visibility.Visible;
    }

    private void Page_SizeChanged(object sender, SizeChangedEventArgs e)
    {
        var compact = e.NewSize.Width < 900;

        Body.Margin = compact ? new Thickness(16, 24, 16, 24) : new Thickness(40, 32, 40, 32);

        Grid.SetColumn(SidePanel, compact ? 0 : 1);
        Grid.SetRow(SidePanel, compact ? 1 : 0);
        Grid.SetColumnSpan(FormCard, compact ? 2 : 1);
        Grid.SetColumnSpan(SidePanel, compact ? 2 : 1);
        FormCard.Margin = compact ? new Thickness(0, 0, 0, 16) : new Thickness(0, 0, 8, 16);
        SidePanel.Margin = compact ? new Thickness(0) : new Thickness(8, 0, 0, 0);
    }
}
