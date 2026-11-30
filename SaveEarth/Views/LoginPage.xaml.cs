using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using SaveEarth.Services;

namespace SaveEarth.Views;

public partial class LoginPage : Page
{
    private bool RegisterMode => RegisterTab.IsChecked == true;

    private string Password => PasswordText.Visibility == Visibility.Visible ? PasswordText.Text : PasswordBox.Password;

    public LoginPage(bool registerMode = false)
    {
        InitializeComponent();

        RegisterTab.IsChecked = registerMode;
        ApplyMode();

        ModeStatusText.Text = Database.IsAvailable
            ? "Mode: Database · Terhubung"
            : "Mode: Offline · data tidak tersimpan";
        ModeDot.Fill = (Brush)FindResource(Database.IsAvailable ? "GoodBrush" : "WarnBrush");
    }

    private void ApplyMode()
    {
        if (!IsInitialized) return;

        HeaderText.Text = RegisterMode ? "Buat akun baru" : "Masuk ke akunmu";
        SubheaderText.Text = RegisterMode
            ? "Daftar untuk mulai mencatat jejak karbonmu."
            : "Lanjutkan perjalanan hijaumu hari ini.";
        PrimaryButton.Content = RegisterMode ? "Daftar" : "Masuk";
        NamePanel.Visibility = RegisterMode ? Visibility.Visible : Visibility.Collapsed;

        ShowError(null);
        EmailError.Visibility = Visibility.Collapsed;
    }

    private void Tab_Checked(object sender, RoutedEventArgs e) => ApplyMode();

    private void Back_Click(object sender, RoutedEventArgs e) => NavService.Go(new WelcomePage());

    private void Email_TextChanged(object sender, TextChangedEventArgs e)
    {
        EmailError.Visibility = Visibility.Collapsed;
    }

    private void ShowPassword_Click(object sender, RoutedEventArgs e)
    {
        var showing = PasswordText.Visibility == Visibility.Visible;

        if (showing)
        {
            PasswordBox.Password = PasswordText.Text;
            PasswordText.Visibility = Visibility.Collapsed;
            PasswordBox.Visibility = Visibility.Visible;
        }
        else
        {
            PasswordText.Text = PasswordBox.Password;
            PasswordBox.Visibility = Visibility.Collapsed;
            PasswordText.Visibility = Visibility.Visible;
        }

        ShowPasswordButton.ToolTip = showing ? "Tampilkan password" : "Sembunyikan password";
    }

    private async void PrimaryButton_Click(object sender, RoutedEventArgs e)
    {
        ShowError(null);

        var email = EmailBox.Text.Trim();
        if (!LooksLikeEmail(email))
        {
            EmailError.Text = "Format email belum valid.";
            EmailError.Visibility = Visibility.Visible;
            return;
        }

        PrimaryButton.IsEnabled = false;
        PrimaryButton.Content = "Memproses...";

        try
        {
            if (RegisterMode)
            {
                await Register(email);
            }
            else
            {
                await Login(email);
            }
        }
        finally
        {
            PrimaryButton.IsEnabled = true;
            PrimaryButton.Content = RegisterMode ? "Daftar" : "Masuk";
        }
    }

    private async Task Login(string email)
    {
        var password = Password;
        if (string.IsNullOrWhiteSpace(password))
        {
            ShowError("Masukkan password kamu.");
            return;
        }

        if (await Task.Run(() => AppState.Current.Login(email, password)) is null)
        {
            ShowError("Email atau password salah.");
            return;
        }

        NavService.Go(new DashboardPage());
    }

    private async Task Register(string email)
    {
        var name = NameBox.Text.Trim();
        var password = Password;

        if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(password))
        {
            ShowError("Lengkapi nama dan password terlebih dahulu.");
            return;
        }

        if (!await Task.Run(() => AppState.Current.RegisterUser(name, email, password)))
        {
            ShowError(AppState.Current.LastRegisterError ?? "Pendaftaran gagal. Coba lagi.");
            return;
        }

        if (await Task.Run(() => AppState.Current.Login(email, password)) is null)
        {
            ShowError("Akun sudah dibuat, tapi gagal masuk. Silakan masuk lewat tab Masuk.");
            return;
        }

        NavService.Go(new DashboardPage());
    }

    private void ShowError(string? message)
    {
        ErrorText.Text = message ?? string.Empty;
        ErrorBox.Visibility = message is null ? Visibility.Collapsed : Visibility.Visible;
    }

    private static bool LooksLikeEmail(string email)
    {
        var at = email.IndexOf('@');
        return at > 0 && email.IndexOf('.', at) > at + 1 && !email.EndsWith('.');
    }
}
