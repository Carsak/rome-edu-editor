using System;
using System.IO;
using System.Text.Json;

namespace EDU_tool;

public sealed class AppSettings
{
    public string? GameFolder { get; set; }
    public string? EduFile { get; set; }
    public decimal RecruitmentMultiplier { get; set; } = 1m;
    public int MinimumRecruitmentCost { get; set; }
    public decimal UpkeepMultiplier { get; set; } = 1m;
    public int MinimumUpkeep { get; set; }
    public bool IncludeRomanCostUnits { get; set; }
    public decimal RomanRecruitmentMultiplier { get; set; } = 1m;
    public decimal RomanUpkeepMultiplier { get; set; } = 1m;
}

public static class AppSettingsStore
{
    private static readonly string SettingsDirectory = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "EDU-tool");
    private static readonly string SettingsPath = Path.Combine(SettingsDirectory, "settings.json");

    public static AppSettings Load()
    {
        try
        {
            if (!File.Exists(SettingsPath)) return new AppSettings();
            return JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(SettingsPath)) ?? new AppSettings();
        }
        catch (IOException) { return new AppSettings(); }
        catch (UnauthorizedAccessException) { return new AppSettings(); }
        catch (JsonException) { return new AppSettings(); }
    }

    public static void Save(AppSettings settings)
    {
        try
        {
            Directory.CreateDirectory(SettingsDirectory);
            File.WriteAllText(SettingsPath, JsonSerializer.Serialize(settings, new JsonSerializerOptions { WriteIndented = true }));
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }
}
