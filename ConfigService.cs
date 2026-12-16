using System.IO;
using System.Text.Json;

namespace DisplayManager;

public static class ConfigService
{
    private static readonly JsonSerializerOptions JsonOpts = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true
    };

    private static string BaseDir => AppContext.BaseDirectory;
    private static string ConfigPath => Path.Combine(BaseDir, "config.json");
    private static string StatePath  => Path.Combine(BaseDir, "state.json");

    public static AppConfig LoadConfig()
    {
        try
        {
            if (File.Exists(ConfigPath))
            {
                var cfg = JsonSerializer.Deserialize<AppConfig>(File.ReadAllText(ConfigPath), JsonOpts);
                if (cfg is not null)
                {
                    cfg.Profiles ??= new();
                    if (cfg.Profiles.Count == 0)
                        SeedDefaults(cfg);
                    return cfg;
                }
            }
        }
        catch { /* битый файл — пересоздаём */ }

        var fresh = new AppConfig();
        SeedDefaults(fresh);
        SaveConfig(fresh);
        return fresh;
    }

    private static void SeedDefaults(AppConfig cfg)
    {
        cfg.Profiles = new List<Profile>
        {
            new() { Name = "Рабочий", Width = 1920, Height = 1080, Refresh = 60 },
            new() { Name = "Целевой", Width = 1280, Height = 720,  Refresh = 60 }
        };
    }

    public static void SaveConfig(AppConfig cfg)
    {
        try { File.WriteAllText(ConfigPath, JsonSerializer.Serialize(cfg, JsonOpts)); }
        catch { /* игнорируем — портативность важнее */ }
    }

    public static AppState LoadState()
    {
        try
        {
            if (File.Exists(StatePath))
            {
                var st = JsonSerializer.Deserialize<AppState>(File.ReadAllText(StatePath), JsonOpts);
                if (st is not null) return st;
            }
        }
        catch { }
        return new AppState();
    }

    public static void SaveState(AppState state)
    {
        try { File.WriteAllText(StatePath, JsonSerializer.Serialize(state, JsonOpts)); }
        catch { }
    }
}