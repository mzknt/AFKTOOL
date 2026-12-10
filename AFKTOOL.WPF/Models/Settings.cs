using System.Text.Json;

namespace AFKTOOL.WPF.Models;

public sealed class Settings
{
    public string Keys { get; set; } = "w";
    public string Interval { get; set; } = "5";
    public string Hold { get; set; } = "3";
    public string Hotkey { get; set; } = "<f2>";
    public string PauseHotkey { get; set; } = "<f3>";
    public string PanicHotkey { get; set; } = "<ctrl>+<alt>+<shift>+q";
    public string OverlayHotkey { get; set; } = "<f4>";
    public bool Immediate { get; set; } = true;
    public bool Back { get; set; } = true;
    public bool Target { get; set; }
    public string Title { get; set; } = "";
    public bool Return { get; set; } = true;
    public bool UseKeys { get; set; } = true;
    public bool UseMouse { get; set; }
    public string MouseMove { get; set; } = "horizontal";
    public string MouseAmp { get; set; } = "120";
    public string MouseButton { get; set; } = "none";
    public string MouseBtnMode { get; set; } = "hold";
    public string MouseInterval { get; set; } = "5";
    public string MouseHold { get; set; } = "3";
    public string Coord { get; set; } = "independent";
    public string MouseDelay { get; set; } = "0";
    public bool KeepAwake { get; set; } = true;
    public bool AlwaysOnTop { get; set; }
    public bool Mini { get; set; }
    public bool AutoStop { get; set; }
    public bool OverlayEnabled { get; set; }
    public string Language { get; set; } = "ru";
    public string Theme { get; set; } = "graphite";
    public bool Autostart { get; set; }
    public bool StartMinimized { get; set; }
    public List<CustomPresetData> CustomPresets { get; set; } = new();
    public List<string> DeletedPresets { get; set; } = new();

    public static Settings CreateDefault() => new();
}

public sealed class CustomPresetData
{
    public string Name { get; set; } = "";
    public Dictionary<string, JsonElement> Values { get; set; } = new();
}
