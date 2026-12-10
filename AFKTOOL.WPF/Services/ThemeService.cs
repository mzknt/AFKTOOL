using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;

namespace AFKTOOL.WPF.Services;

public static class ThemeService
{
    public const string Graphite = "graphite";
    public const string Legacy = "legacy";
    public const string Light = "light";
    public const string Dark = "dark";

    private static readonly Dictionary<string, string> Files = new(StringComparer.OrdinalIgnoreCase)
    {
        [Graphite] = "Graphite.xaml",
        [Legacy] = "Legacy.xaml",
        [Light] = "Light.xaml",
        [Dark] = "Dark.xaml",
    };

    private static ResourceDictionary? _current;

    public static string Current { get; private set; } = Graphite;

    public static event EventHandler? Changed;

    public static string Normalize(string? theme)
    {
        if (string.IsNullOrWhiteSpace(theme))
        {
            return Graphite;
        }
        var value = theme.Trim().ToLowerInvariant();
        return Files.ContainsKey(value) ? value : Graphite;
    }

    public static void Apply(string? theme)
    {
        var normalized = Normalize(theme);
        var app = Application.Current;
        if (app is null)
        {
            Current = normalized;
            return;
        }

        if (_current is not null && Current == normalized)
        {
            return;
        }

        var merged = app.Resources.MergedDictionaries;
        if (_current is not null && merged.Contains(_current))
        {
            merged.Remove(_current);
        }
        else
        {
            for (var i = merged.Count - 1; i >= 0; i--)
            {
                var source = merged[i].Source?.OriginalString;
                if (source is not null &&
                    Files.Values.Any(file => source.EndsWith(file, StringComparison.OrdinalIgnoreCase)))
                {
                    merged.RemoveAt(i);
                }
            }
        }

        var dictionary = new ResourceDictionary
        {
            Source = new Uri($"Themes/{Files[normalized]}", UriKind.Relative),
        };
        merged.Add(dictionary);
        _current = dictionary;
        Current = normalized;
        Changed?.Invoke(null, EventArgs.Empty);
    }
}
