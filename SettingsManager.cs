using System;
using System.IO;
using System.Collections.Generic;
using Newtonsoft.Json;

public class AppSettings
{
    public string? Destination { get; set; }

    // Map of system identifier -> relative default save path on media
    public Dictionary<string, string>? DefaultSavePaths { get; set; }

    // Map of media root (e.g., "E:\\") -> system key (e.g., "NintendoDS")
    public Dictionary<string, string>? MediaAssignments { get; set; }
}

public static class SettingsManager
{
    private static string GetSettingsPath()
    {
        var dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "GBACartBackup");
        Directory.CreateDirectory(dir);
        return Path.Combine(dir, "settings.json");
    }

    public static AppSettings Load()
    {
        try
        {
            var path = GetSettingsPath();
            if (!File.Exists(path)) return CreateDefaultSettings();
            var json = File.ReadAllText(path);
            var s = JsonConvert.DeserializeObject<AppSettings>(json);
            return s ?? CreateDefaultSettings();
        }
        catch { return CreateDefaultSettings(); }
    }

    public static void Save(AppSettings settings)
    {
        try
        {
            var path = GetSettingsPath();
            var json = JsonConvert.SerializeObject(settings, Formatting.Indented);
            File.WriteAllText(path, json);
        }
        catch { }
    }

    private static AppSettings CreateDefaultSettings()
    {
        var s = new AppSettings();
        s.DefaultSavePaths = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            { "NintendoDS", "roms\\nds\\saves" },
            { "GameBoyAdvance", "SAVEGAME" },
            { "GameBoyColor", "" },
            { "GameBoy", "" }
        };
        s.MediaAssignments = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        return s;
    }

    // Helper to get a configured default path for a given system key
    public static string GetDefaultSavePathFor(string systemKey)
    {
        try
        {
            var s = Load();
            if (s.DefaultSavePaths != null && s.DefaultSavePaths.TryGetValue(systemKey, out var path))
                return path ?? string.Empty;
        }
        catch { }

        return string.Empty;
    }

    // Helper to set and persist a default path for a system
    public static void SetDefaultSavePathFor(string systemKey, string path)
    {
        try
        {
            var s = Load();
            if (s.DefaultSavePaths == null)
                s.DefaultSavePaths = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            s.DefaultSavePaths[systemKey] = path ?? string.Empty;
            Save(s);
        }
        catch { }
    }

    // Get assigned system for a specific media root (e.g., "E:\\")
    public static string? GetAssignedSystemForRoot(string mediaRoot)
    {
        try
        {
            var s = Load();
            if (s.MediaAssignments != null && s.MediaAssignments.TryGetValue(mediaRoot, out var sys))
                return string.IsNullOrWhiteSpace(sys) ? null : sys;
        }
        catch { }
        return null;
    }

    // Set and persist assignment of a media root to a system key
    public static void SetAssignedSystemForRoot(string mediaRoot, string? systemKey)
    {
        try
        {
            var s = Load();
            if (s.MediaAssignments == null)
                s.MediaAssignments = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

            if (string.IsNullOrWhiteSpace(systemKey))
            {
                // remove assignment
                if (s.MediaAssignments.ContainsKey(mediaRoot))
                    s.MediaAssignments.Remove(mediaRoot);
            }
            else
            {
                s.MediaAssignments[mediaRoot] = systemKey!;
            }

            Save(s);
        }
        catch { }
    }
}
