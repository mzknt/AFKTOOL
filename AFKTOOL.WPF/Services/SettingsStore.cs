using System.IO;
using System.Text.Encodings.Web;
using System.Text.Json;
using AFKTOOL.WPF.Models;

namespace AFKTOOL.WPF.Services;

public static class SettingsStore
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        PropertyNameCaseInsensitive = true,
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    public static string SettingsDirectory =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "AFKTOOL");

    public static string SettingsPath => Path.Combine(SettingsDirectory, "settings.json");

    private static string LegacySettingsPath =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "GTA_AFK", "settings.json");

    public static Settings Load()
    {
        foreach (var path in new[] { SettingsPath, LegacySettingsPath })
        {
            try
            {
                if (!File.Exists(path))
                {
                    continue;
                }
                var json = File.ReadAllText(path);
                var settings = JsonSerializer.Deserialize<Settings>(json, JsonOptions);
                if (settings is not null)
                {
                    return Normalize(settings);
                }
            }
            catch
            {
                // повреждённый файл — пробуем следующий или значения по умолчанию
            }
        }
        return Normalize(new Settings());
    }

    public static void Save(Settings settings)
    {
        try
        {
            Directory.CreateDirectory(SettingsDirectory);
            var json = JsonSerializer.Serialize(settings, JsonOptions);
            var temp = SettingsPath + ".tmp";
            File.WriteAllText(temp, json);
            File.Move(temp, SettingsPath, true);
        }
        catch
        {
            // не даём ошибке записи уронить приложение
        }
    }

    public static bool Export(Settings settings, string path)
    {
        try
        {
            var json = JsonSerializer.Serialize(settings, JsonOptions);
            File.WriteAllText(path, json);
            return true;
        }
        catch
        {
            return false;
        }
    }

    public static Settings? Import(string path)
    {
        try
        {
            var json = File.ReadAllText(path);
            var settings = JsonSerializer.Deserialize<Settings>(json, JsonOptions);
            return settings is null ? null : Normalize(settings);
        }
        catch
        {
            return null;
        }
    }

    private static Settings Normalize(Settings settings)
    {
        settings.Keys ??= "w";
        settings.Interval ??= "5";
        settings.Hold ??= "3";
        settings.Hotkey ??= "<f2>";
        settings.PauseHotkey ??= "<f3>";
        settings.PanicHotkey ??= "<ctrl>+<alt>+<shift>+q";
        settings.OverlayHotkey ??= "<f4>";
        settings.Title ??= "";
        settings.MouseMove ??= "horizontal";
        settings.MouseAmp ??= "120";
        settings.MouseButton ??= "none";
        settings.MouseBtnMode ??= "hold";
        settings.MouseInterval ??= "5";
        settings.MouseHold ??= "3";
        settings.Coord ??= "independent";
        settings.MouseDelay ??= "0";
        settings.Language ??= "ru";
        settings.Language = settings.Language.StartsWith("en", StringComparison.OrdinalIgnoreCase) ? "en" : "ru";
        settings.Theme = ThemeService.Normalize(settings.Theme);
        settings.CustomPresets ??= new();
        settings.DeletedPresets ??= new();

        settings.MouseMove = settings.MouseMove switch
        {
            "Нет" => "none",
            "Влево-вправо" => "horizontal",
            "Вверх-вниз" => "vertical",
            "Круг" => "circle",
            _ => settings.MouseMove,
        };
        settings.MouseButton = settings.MouseButton switch
        {
            "Нет" => "none",
            "Левая" => "left",
            "Правая" => "right",
            "Средняя" => "middle",
            _ => settings.MouseButton,
        };
        settings.MouseBtnMode = settings.MouseBtnMode switch
        {
            "Зажать на время удержания" => "hold",
            "Один клик" => "click",
            _ => settings.MouseBtnMode,
        };
        settings.Coord = settings.Coord switch
        {
            "Независимо" => "independent",
            "Вместе" => "together",
            _ => settings.Coord,
        };
        if (settings.Title == "none")
        {
            settings.Title = "";
            settings.Target = false;
        }

        var builtinNames = new HashSet<string>(PresetCatalog.Builtins.Select(p => p.Name), StringComparer.OrdinalIgnoreCase);
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var cleaned = new List<CustomPresetData>();
        foreach (var preset in settings.CustomPresets)
        {
            if (preset is null || string.IsNullOrWhiteSpace(preset.Name))
            {
                continue;
            }
            var name = preset.Name.Trim();
            if (name.Length > 40 || builtinNames.Contains(name) || !seen.Add(name))
            {
                continue;
            }
            var values = new Dictionary<string, JsonElement>();
            foreach (var (key, value) in preset.Values ?? new())
            {
                if (!PresetFields.All.Contains(key))
                {
                    continue;
                }
                if (value.ValueKind is JsonValueKind.String or JsonValueKind.True or JsonValueKind.False or JsonValueKind.Number)
                {
                    values[key] = value;
                }
            }
            cleaned.Add(new CustomPresetData { Name = name, Values = values });
        }
        settings.CustomPresets = cleaned;

        var deleted = new List<string>();
        var deletedSeen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var name in settings.DeletedPresets)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                continue;
            }
            var trimmed = name.Trim();
            if (builtinNames.Contains(trimmed) && deletedSeen.Add(trimmed))
            {
                deleted.Add(trimmed);
            }
        }
        settings.DeletedPresets = deleted;
        return settings;
    }
}
