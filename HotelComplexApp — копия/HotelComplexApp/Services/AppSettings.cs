using System.Text.Json;

namespace HotelComplexApp.Services;

public record SettingsData(string FontFamily, float FontSize, string Theme);

public static class AppSettings
{
    public static readonly string[] FontFamilies =
        { "Calibri", "Segoe UI", "Arial", "Tahoma", "Verdana", "Times New Roman" };

    public static readonly string[] Themes = { "Кофе", "Океан", "Лес", "Графит" };

    public const string DefaultFamily = "Calibri";
    public const float DefaultSize = 10f;

    public const float MinFontSize = 8f;
    public const float MaxFontSize = 14f;

    public static string FontFamily { get; set; } = DefaultFamily;
    public static float FontSize { get; set; } = DefaultSize;
    public static string Theme { get; set; } = "Кофе";

    private static string FilePath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "HotelComplexApp", "settings_v2.json");

    public static void Load()
    {
        try
        {
            if (!File.Exists(FilePath)) return;

            var data = JsonSerializer.Deserialize<SettingsData>(File.ReadAllText(FilePath));
            if (data == null) return;

            if (FontFamilies.Contains(data.FontFamily)) FontFamily = data.FontFamily;
            if (data.FontSize >= MinFontSize && data.FontSize <= MaxFontSize) FontSize = data.FontSize;
            if (Themes.Contains(data.Theme)) Theme = data.Theme;
        }
        catch
        {
        }
    }

    public static void Save()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
            File.WriteAllText(FilePath,
                JsonSerializer.Serialize(new SettingsData(FontFamily, FontSize, Theme)));
        }
        catch
        {
        }
    }

    public static void Reset()
    {
        FontFamily = DefaultFamily;
        FontSize = DefaultSize;
        Theme = "Кофе";
    }

    public static Font CreateFont() => new(FontFamily, FontSize);

    public static void Apply(Form form)
    {
        form.Font = CreateFont();
        AppTheme.Apply(form);
    }

    public static Color BackColorFor(string theme) => AppTheme.PaletteFor(theme).Bg;

    public static Color CurrentBackColor() => BackColorFor(Theme);
}