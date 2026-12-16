using System.Windows;

namespace DisplayManager;

public partial class App : Application
{
    public AppConfig Config { get; private set; } = null!;
    public AppState  State  { get; private set; } = null!;
    public TrayService Tray { get; private set; } = null!;

    private MainWindow? _main;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        // DPI-режим для WinForms (трей) — до первого обращения к WinForms
        System.Windows.Forms.Application.SetHighDpiMode(
            System.Windows.Forms.HighDpiMode.PerMonitorV2);

        Config = ConfigService.LoadConfig();
        State  = ConfigService.LoadState();

        // Тема до создания окна
        ThemeManager.Apply(Config.Theme != "light", save: false);

        if (Config.Default is null)
        {
            var cur = DisplayService.GetCurrent();
            if (cur is not null)
            {
                Config.Default = new Profile
                {
                    Name = "По умолчанию",
                    Width = cur.Width, Height = cur.Height, Refresh = cur.Refresh
                };
                ConfigService.SaveConfig(Config);
            }
        }

        Tray = new TrayService(
            onShow:   () => Dispatcher.Invoke(ShowMain),
            onToggle: () => Dispatcher.Invoke(() => _main?.ToggleProfile()),
            onExit:   () => Dispatcher.Invoke(ExitApp)
        );

        _main = new MainWindow();
        _main.Show();
        _main.CenterOnScreen();
    }

    public void ShowMain()
    {
        if (_main is null) return;
        _main.Show();
        _main.WindowState = WindowState.Normal;
        _main.Activate();
        Tray.Hide();
    }

    public void HideToTray()
    {
        _main?.Hide();
        Tray.Show();
    }

    public void ExitApp()
    {
        Tray.Dispose();
        Shutdown();
    }
}