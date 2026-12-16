using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace DisplayManager;

public partial class MainWindow : Window
{
    private readonly App _app;
    private readonly ObservableCollection<ProfileVm> _items = new();

    public MainWindow()
    {
        InitializeComponent();
        _app = (App)Application.Current;
        ProfilesList.ItemsSource = _items;

        LoadProfilesIntoUi();
        RefreshCurrentMode();
        RefreshDefaultText();
        SyncThemeSwitch();

        Closing += (_, e) =>
        {
            e.Cancel = true;
            _app.HideToTray();
        };
    }

    public void CenterOnScreen()
    {
        var wa = SystemParameters.WorkArea;
        Left = wa.Left + (wa.Width  - ActualWidth)  / 2;
        Top  = wa.Top  + (wa.Height - ActualHeight) / 2;
    }

    // ---------- Кастомная шапка ----------

    private void Header_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ChangedButton == MouseButton.Left)
            DragMove();
    }

    private void Minimize_Click(object sender, RoutedEventArgs e)
        => WindowState = WindowState.Minimized;

    private void Close_Click(object sender, RoutedEventArgs e)
        => _app.HideToTray();

    // ---------- Тема ----------

    private void SyncThemeSwitch()
        => ThemeSwitch.IsChecked = !ThemeManager.IsDark;

    private void ThemeSwitch_Click(object sender, RoutedEventArgs e)
    {
        var dark = ThemeSwitch.IsChecked != true;   // выключен -> тёмная
        ThemeManager.Apply(dark);
    }

    // ---------- UI helpers ----------

    private void LoadProfilesIntoUi()
    {
        _items.Clear();
        foreach (var p in _app.Config.Profiles)
            _items.Add(new ProfileVm(p));
    }

    private void RefreshCurrentMode()
    {
        var cur = DisplayService.GetCurrent();
        CurrentModeText.Text = cur is null
            ? "не удалось прочитать"
            : $"{cur.Width}×{cur.Height} @ {cur.Refresh} Гц";
    }

    private void RefreshDefaultText()
    {
        var d = _app.Config.Default;
        DefaultProfileText.Text = d is null
            ? "не задан"
            : $"{d.Width}×{d.Height} @ {d.Refresh} Гц";
    }

    // ---------- Команды ----------

    private void ApplyProfile_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: ProfileVm vm }) return;
        ApplyProfile(vm.Profile);
    }

    private void EditProfile_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: ProfileVm vm }) return;

        var dlg = new ProfileDialog(vm.Profile.Clone(), "Редактировать профиль") { Owner = this };
        if (dlg.ShowDialog() == true)
        {
            vm.Profile.Name    = dlg.Result.Name;
            vm.Profile.Width   = dlg.Result.Width;
            vm.Profile.Height  = dlg.Result.Height;
            vm.Profile.Refresh = dlg.Result.Refresh;
            vm.RefreshDisplay();
            ConfigService.SaveConfig(_app.Config);
        }
    }

    private void DeleteProfile_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: ProfileVm vm }) return;

        if (_app.Config.Profiles.Count <= 1)
        {
            MessageBox.Show(this, "Нельзя удалить последний профиль.", "DisplayManager",
                MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        _app.Config.Profiles.Remove(vm.Profile);
        _items.Remove(vm);
        ConfigService.SaveConfig(_app.Config);
    }

    private void AddProfile_Click(object sender, RoutedEventArgs e)
    {
        var cur = DisplayService.GetCurrent() ?? new DisplayMode(1920, 1080, 60);
        var seed = new Profile
        {
            Name = $"Профиль {_app.Config.Profiles.Count + 1}",
            Width = cur.Width, Height = cur.Height, Refresh = cur.Refresh
        };

        var dlg = new ProfileDialog(seed, "Новый профиль") { Owner = this };
        if (dlg.ShowDialog() == true)
        {
            _app.Config.Profiles.Add(dlg.Result);
            _items.Add(new ProfileVm(dlg.Result));
            ConfigService.SaveConfig(_app.Config);
        }
    }

    private void SaveDefault_Click(object sender, RoutedEventArgs e)
    {
        var cur = DisplayService.GetCurrent();
        if (cur is null) return;
        _app.Config.Default = new Profile
        {
            Name = "По умолчанию",
            Width = cur.Width, Height = cur.Height, Refresh = cur.Refresh
        };
        ConfigService.SaveConfig(_app.Config);
        RefreshDefaultText();
    }

    private void Toggle_Click(object sender, RoutedEventArgs e) => ToggleProfile();

    // ---------- Логика ----------

    public void ToggleProfile()
    {
        var cur = DisplayService.GetCurrent();
        if (cur is null) return;

        Profile? target;
        if (_app.Config.Default is not null && !Matches(_app.Config.Default, cur))
            target = _app.Config.Default;
        else
            target = _app.Config.Profiles.FirstOrDefault(p => !Matches(p, cur));

        if (target is null)
        {
            MessageBox.Show(this, "Нет альтернативного профиля для переключения.", "DisplayManager",
                MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        ApplyProfile(target);
    }

    private void ApplyProfile(Profile profile)
    {
        if (!DisplayService.IsSupported(profile.Width, profile.Height, profile.Refresh))
        {
            ShowCrunDialog(profile);
            return;
        }

        var (ok, message) = DisplayService.Apply(profile.Width, profile.Height, profile.Refresh);
        if (!ok)
        {
            MessageBox.Show(this, message, "Ошибка применения режима",
                MessageBoxButton.OK, MessageBoxImage.Error);
            return;
        }

        Dispatcher.InvokeAsync(async () =>
        {
            await Task.Delay(150);
            RefreshCurrentMode();
        });
    }

    private static bool Matches(Profile p, DisplayMode m)
        => p.Width == m.Width && p.Height == m.Height && Math.Abs(p.Refresh - m.Refresh) <= 1;

    private void ShowCrunDialog(Profile profile)
    {
        var cru = FindCru();
        var msg = $"Разрешение {profile.Width}×{profile.Height} @ {profile.Refresh} Гц " +
                  "не поддерживается системой.\n\n" +
                  "Добавьте его через CRU (Custom Resolution Utility) " +
                  "или панель управления видеокартой.";

        if (cru is not null)
        {
            var res = MessageBox.Show(this, msg + "\n\nОткрыть CRU?",
                "Режим не поддерживается", MessageBoxButton.YesNo, MessageBoxImage.Warning);
            if (res == MessageBoxResult.Yes)
            {
                try
                {
                    System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
                    {
                        FileName = cru, UseShellExecute = true
                    });
                }
                catch
                {
                    MessageBox.Show(this, "Не удалось запустить CRU.exe.", "DisplayManager",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }
        else
        {
            MessageBox.Show(this,
                msg + "\n\nCRU.exe не найден рядом с приложением. " +
                "Скачайте CRU и положите рядом с DisplayManager.exe.",
                "Режим не поддерживается", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private static string? FindCru()
    {
        var candidates = new[]
        {
            System.IO.Path.Combine(AppContext.BaseDirectory, "CRU.exe"),
            System.IO.Path.Combine(AppContext.BaseDirectory, "bin", "CRU.exe"),
        };
        return candidates.FirstOrDefault(System.IO.File.Exists);
    }
}

public sealed class ProfileVm : System.ComponentModel.INotifyPropertyChanged
{
    public Profile Profile { get; }
    public ProfileVm(Profile p) => Profile = p;
    public string Display => $"{Profile.Name} — {Profile.Width}×{Profile.Height} @ {Profile.Refresh} Гц";
    public void RefreshDisplay() =>
        PropertyChanged?.Invoke(this, new System.ComponentModel.PropertyChangedEventArgs(nameof(Display)));
    public event System.ComponentModel.PropertyChangedEventHandler? PropertyChanged;
}