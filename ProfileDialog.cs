using System.Windows;
using System.Windows.Controls;

namespace DisplayManager;

public sealed class ProfileDialog : Window
{
    private readonly TextBox _name;
    private readonly TextBox _w;
    private readonly TextBox _h;
    private readonly TextBox _r;

    public Profile Result { get; private set; }

    public ProfileDialog(Profile seed, string title)
    {
        Result = seed;

        Title = title;
        Width = 340;
        Height = 280;
        ResizeMode = ResizeMode.NoResize;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        WindowStyle = WindowStyle.SingleBorderWindow;

        var grid = new Grid { Margin = new Thickness(16) };
        for (int i = 0; i < 5; i++) grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(80) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

        _name = MakeBox(seed.Name);
        _w    = MakeBox(seed.Width.ToString());
        _h    = MakeBox(seed.Height.ToString());
        _r    = MakeBox(seed.Refresh.ToString());

        AddRow(grid, 0, "Название", _name);
        AddRow(grid, 1, "Ширина",   _w);
        AddRow(grid, 2, "Высота",   _h);
        AddRow(grid, 3, "Частота",  _r);

        var buttons = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right,
            VerticalAlignment = VerticalAlignment.Bottom
        };
        var ok = new Button { Content = "Сохранить", Width = 100, Margin = new Thickness(0, 0, 8, 0) };
        ok.Style = (Style)Application.Current.Resources["AccentButton"];
        ok.Click += Ok_Click;

        var cancel = new Button { Content = "Отмена", Width = 100 };
        cancel.Style = (Style)Application.Current.Resources["BaseButton"];
        cancel.Click += (_, _) => { DialogResult = false; Close(); };

        buttons.Children.Add(ok);
        buttons.Children.Add(cancel);

        Grid.SetRow(buttons, 5);
        Grid.SetColumnSpan(buttons, 2);
        grid.Children.Add(buttons);

        Content = grid;
    }

    private static TextBox MakeBox(string text) => new()
    {
        Text = text,
        Style = (Style)Application.Current.Resources["DarkTextBox"],
        Margin = new Thickness(0, 4, 0, 4)
    };

    private static void AddRow(Grid grid, int row, string label, TextBox box)
    {
        var tb = new TextBlock
        {
            Text = label,
            VerticalAlignment = VerticalAlignment.Center,
            Foreground = (System.Windows.Media.Brush)Application.Current.Resources["MutedBrush"],
            Margin = new Thickness(0, 4, 8, 4)
        };
        Grid.SetRow(tb, row); Grid.SetColumn(tb, 0);
        Grid.SetRow(box, row); Grid.SetColumn(box, 1);
        grid.Children.Add(tb);
        grid.Children.Add(box);
    }

    private void Ok_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(_name.Text))
        {
            MessageBox.Show(this, "Введите название профиля.", "DisplayManager");
            return;
        }
        if (!int.TryParse(_w.Text, out var w) || w < 640 || w > 10000)
        {
            MessageBox.Show(this, "Некорректная ширина (640–10000).", "DisplayManager");
            return;
        }
        if (!int.TryParse(_h.Text, out var h) || h < 480 || h > 10000)
        {
            MessageBox.Show(this, "Некорректная высота (480–10000).", "DisplayManager");
            return;
        }
        if (!int.TryParse(_r.Text, out var r) || r < 24 || r > 500)
        {
            MessageBox.Show(this, "Некорректная частота (24–500).", "DisplayManager");
            return;
        }

        Result = new Profile
        {
            Name = _name.Text.Trim(),
            Width = w, Height = h, Refresh = r
        };
        DialogResult = true;
        Close();
    }
}