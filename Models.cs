namespace DisplayManager;

public sealed class Profile
{
    public string Name { get; set; } = "";
    public int Width { get; set; }
    public int Height { get; set; }
    public int Refresh { get; set; }

    public Profile Clone() => new() { Name = Name, Width = Width, Height = Height, Refresh = Refresh };
    public override string ToString() => $"{Name} — {Width}×{Height} @ {Refresh} Гц";
}

public sealed class AppState
{
    public Profile? Previous { get; set; }
}

public sealed class AppConfig
{
    public List<Profile> Profiles { get; set; } = new();
    public Profile? Default { get; set; }
    /// <summary>"dark" или "light".</summary>
    public string Theme { get; set; } = "dark";
}