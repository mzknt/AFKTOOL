using System.Text.Json;
using AFKTOOL.WPF.Services;

namespace AFKTOOL.WPF.Models;

public sealed class PresetItem
{
    public required string Name { get; init; }
    public required string Sub { get; init; }
    public required bool IsBuiltin { get; init; }
    public required Dictionary<string, object?> Values { get; init; }

    public string DisplayName
    {
        get
        {
            var name = IsBuiltin ? LocalizationService.Tr(Name) : Name;
            return name.Length > 18 ? name[..17] + "…" : name;
        }
    }

    public string DisplaySub
    {
        get
        {
            var sub = IsBuiltin ? LocalizationService.Tr(Sub) : Sub;
            return sub.Length > 26 ? sub[..25] + "…" : sub;
        }
    }
}

public static class PresetCatalog
{
    public static readonly IReadOnlyList<PresetItem> Builtins = new List<PresetItem>
    {
        new()
        {
            Name = "GTA / MMO",
            Sub = "W + камера",
            IsBuiltin = true,
            Values = new()
            {
                ["use_keys"] = true, ["use_mouse"] = true, ["keys"] = "w",
                ["interval"] = "5", ["hold"] = "3", ["back"] = true,
                ["mouse_move"] = "horizontal", ["mouse_amp"] = "120",
                ["mouse_button"] = "none", ["mouse_btn_mode"] = "hold",
                ["mouse_interval"] = "5", ["mouse_hold"] = "3",
                ["coord"] = "independent",
            },
        },
        new()
        {
            Name = "Спокойно",
            Sub = "раз в 10 минут",
            IsBuiltin = true,
            Values = new()
            {
                ["use_keys"] = true, ["use_mouse"] = false, ["keys"] = "w",
                ["interval"] = "10", ["hold"] = "2", ["back"] = true,
            },
        },
        new()
        {
            Name = "Активно",
            Sub = "раз в минуту",
            IsBuiltin = true,
            Values = new()
            {
                ["use_keys"] = true, ["use_mouse"] = true, ["keys"] = "w",
                ["interval"] = "1", ["hold"] = "2", ["back"] = true,
                ["mouse_move"] = "circle", ["mouse_amp"] = "160",
                ["mouse_button"] = "none", ["mouse_btn_mode"] = "hold",
                ["mouse_interval"] = "1", ["mouse_hold"] = "2",
                ["coord"] = "independent",
            },
        },
        new()
        {
            Name = "Только мышь",
            Sub = "без клавиш",
            IsBuiltin = true,
            Values = new()
            {
                ["use_keys"] = false, ["use_mouse"] = true,
                ["mouse_move"] = "circle", ["mouse_amp"] = "200",
                ["mouse_button"] = "none", ["mouse_btn_mode"] = "hold",
                ["mouse_interval"] = "2", ["mouse_hold"] = "2",
                ["coord"] = "independent",
            },
        },
    };

    public static List<PresetItem> CreateItems(Settings settings)
    {
        var deleted = new HashSet<string>(settings.DeletedPresets, StringComparer.OrdinalIgnoreCase);
        var items = Builtins
            .Where(p => !deleted.Contains(p.Name))
            .Select(Clone)
            .ToList();

        foreach (var custom in settings.CustomPresets)
        {
            var values = new Dictionary<string, object?>();
            foreach (var (key, value) in custom.Values)
            {
                if (PresetFields.All.Contains(key))
                {
                    values[key] = ToObject(value);
                }
            }
            items.Add(new PresetItem
            {
                Name = custom.Name,
                Sub = Summary(values),
                IsBuiltin = false,
                Values = values,
            });
        }
        return items;
    }

    public static string Summary(Dictionary<string, object?> values)
    {
        var parts = new List<string>();
        var useKeys = values.TryGetValue("use_keys", out var uk) ? AsBool(uk, true) : true;
        if (useKeys)
        {
            var keys = ParseKeys(AsString(values.GetValueOrDefault("keys"), ""));
            if (keys.Count > 0)
            {
                parts.Add(string.Join("+", keys.Select(k => k.ToUpperInvariant())));
            }
        }
        if (values.TryGetValue("use_mouse", out var um) && AsBool(um, false))
        {
            parts.Add(LocalizationService.CurrentLanguage == "en" ? "mouse" : "мышь");
        }
        var interval = AsString(values.GetValueOrDefault("interval"), "");
        if (!string.IsNullOrWhiteSpace(interval))
        {
            parts.Add($"{interval} {(LocalizationService.CurrentLanguage == "en" ? "min" : "мин")}");
        }
        return parts.Count > 0
            ? string.Join(" · ", parts)
            : (LocalizationService.CurrentLanguage == "en" ? "custom" : "свой набор");
    }

    public static List<string> ParseKeys(string text)
    {
        var keys = new List<string>();
        foreach (var part in text.Replace("+", ",").Split(',', StringSplitOptions.RemoveEmptyEntries))
        {
            var key = part.Trim().ToLowerInvariant();
            if (key.Length > 0 && !keys.Contains(key))
            {
                keys.Add(key);
            }
        }
        return keys;
    }

    public static object? ToObject(JsonElement element) => element.ValueKind switch
    {
        JsonValueKind.True => true,
        JsonValueKind.False => false,
        JsonValueKind.String => element.GetString(),
        JsonValueKind.Number => element.GetRawText(),
        _ => null,
    };

    public static JsonElement ToJson(object? value) => value switch
    {
        bool b => JsonSerializer.SerializeToElement(b),
        string s => JsonSerializer.SerializeToElement(s),
        int i => JsonSerializer.SerializeToElement(i.ToString()),
        long l => JsonSerializer.SerializeToElement(l.ToString()),
        double d => JsonSerializer.SerializeToElement(d.ToString(System.Globalization.CultureInfo.InvariantCulture)),
        _ => JsonSerializer.SerializeToElement(value?.ToString() ?? ""),
    };

    public static string AsString(object? value, string fallback = "") => value switch
    {
        string s => s,
        bool b => b ? "true" : "false",
        null => fallback,
        _ => value.ToString() ?? fallback,
    };

    public static bool AsBool(object? value, bool fallback = false) => value switch
    {
        bool b => b,
        string s when bool.TryParse(s, out var result) => result,
        _ => fallback,
    };

    public static double AsDouble(object? value, double fallback = 0) => value switch
    {
        string s when double.TryParse(s.Replace(',', '.'), System.Globalization.NumberStyles.Float,
            System.Globalization.CultureInfo.InvariantCulture, out var result) => result,
        double d => d,
        _ => fallback,
    };

    private static PresetItem Clone(PresetItem item) => new()
    {
        Name = item.Name,
        Sub = item.Sub,
        IsBuiltin = item.IsBuiltin,
        Values = new Dictionary<string, object?>(item.Values),
    };
}

public static class PresetFields
{
    public static readonly HashSet<string> All = new(StringComparer.Ordinal)
    {
        "use_keys", "keys", "interval", "hold", "back",
        "use_mouse", "mouse_move", "mouse_amp", "mouse_button",
        "mouse_btn_mode", "mouse_interval", "mouse_hold",
        "coord", "mouse_delay",
        "target", "title", "return",
    };
}
