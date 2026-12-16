using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace DisplayManager;

public sealed class TrayService : IDisposable
{
    private readonly NotifyIcon _icon;
    private readonly Action _onShow;
    private readonly Action _onToggle;
    private readonly Action _onExit;

    public TrayService(Action onShow, Action onToggle, Action onExit)
    {
        _onShow = onShow;
        _onToggle = onToggle;
        _onExit = onExit;

        var menu = new ContextMenuStrip();
        menu.Items.Add("Показать", null, (_, _) => _onShow());
        menu.Items.Add("Переключить", null, (_, _) => _onToggle());
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Выход", null, (_, _) => _onExit());

        _icon = new NotifyIcon
        {
            Icon = LoadIcon(),
            Text = "DisplayManager",
            ContextMenuStrip = menu,
            Visible = false
        };
        _icon.DoubleClick += (_, _) => _onShow();
    }

    private static Icon LoadIcon()
    {
        try
        {
            var p = Path.Combine(AppContext.BaseDirectory, "icon.ico");
            if (File.Exists(p)) return new Icon(p);
        }
        catch { /* fallthrough */ }
        return SystemIcons.Application;
    }

    public void Show() => _icon.Visible = true;
    public void Hide() => _icon.Visible = false;
    public void Dispose()
    {
        _icon.Visible = false;
        _icon.Dispose();
    }
}