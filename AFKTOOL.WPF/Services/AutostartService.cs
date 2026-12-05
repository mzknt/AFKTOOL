using System.IO;
using Microsoft.Win32;

namespace AFKTOOL.WPF.Services;

public static class AutostartService
{
    private const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string ValueName = "AFKTOOL";
    public const string AutostartArgument = "--autostart";

    public static string ExecutablePath => Environment.ProcessPath ?? "";

    public static bool IsSupported =>
        !string.IsNullOrWhiteSpace(ExecutablePath) &&
        File.Exists(ExecutablePath) &&
        Path.GetFileName(ExecutablePath).Equals("AFKTOOL.exe", StringComparison.OrdinalIgnoreCase);

    public static bool IsEnabled()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(RunKeyPath);
            var value = key?.GetValue(ValueName) as string;
            return !string.IsNullOrWhiteSpace(value) &&
                   value.Contains(ExecutablePath, StringComparison.OrdinalIgnoreCase);
        }
        catch
        {
            return false;
        }
    }

    public static bool SetEnabled(bool enabled)
    {
        if (!IsSupported)
        {
            return false;
        }
        try
        {
            using var key = Registry.CurrentUser.CreateSubKey(RunKeyPath, true);
            if (key is null)
            {
                return false;
            }
            if (enabled)
            {
                key.SetValue(ValueName, $"\"{ExecutablePath}\" {AutostartArgument}", RegistryValueKind.String);
            }
            else
            {
                key.DeleteValue(ValueName, false);
            }
            return true;
        }
        catch
        {
            return false;
        }
    }
}
