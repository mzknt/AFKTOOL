namespace AFKTOOL.WPF.Services;

public static class ScanCodes
{
    public static readonly IReadOnlyDictionary<string, int> Map = Build();

    public static readonly IReadOnlyDictionary<string, string> Labels = new Dictionary<string, string>
    {
        ["shift"] = "Shift",
        ["ctrl"] = "Ctrl",
        ["alt"] = "Alt",
        ["space"] = "Space",
        ["enter"] = "Enter",
        ["esc"] = "Esc",
        ["tab"] = "Tab",
    };

    public static readonly IReadOnlyDictionary<string, string> Opposite = new Dictionary<string, string>
    {
        ["w"] = "s",
        ["s"] = "w",
        ["a"] = "d",
        ["d"] = "a",
    };

    public static string Label(string key) =>
        Labels.TryGetValue(key, out var label) ? label : key.ToUpperInvariant();

    private static IReadOnlyDictionary<string, int> Build()
    {
        var codes = new Dictionary<string, int>();
        AddRow(codes, "qwertyuiop", 0x10);
        AddRow(codes, "asdfghjkl", 0x1E);
        AddRow(codes, "zxcvbnm", 0x2C);
        for (var i = 0; i < 10; i++)
        {
            codes[(i == 9 ? "0" : (i + 1).ToString())] = 0x02 + i;
        }
        codes["space"] = 0x39;
        codes["shift"] = 0x2A;
        codes["ctrl"] = 0x1D;
        codes["alt"] = 0x38;
        codes["tab"] = 0x0F;
        codes["enter"] = 0x1C;
        codes["esc"] = 0x01;
        return codes;
    }

    private static void AddRow(Dictionary<string, int> codes, string row, int start)
    {
        for (var i = 0; i < row.Length; i++)
        {
            codes[row[i].ToString()] = start + i;
        }
    }
}
