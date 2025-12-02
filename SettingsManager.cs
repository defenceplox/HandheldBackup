using System;
using System.IO;
using System.Collections.Generic;
using Newtonsoft.Json;

public class AppSettings
{
    public string? Destination { get; set; }

    // Map of system identifier -> relative default save path on media
    public Dictionary<string, string>? DefaultSavePaths { get; set; }

    // Map of media root (e.g., "E:\") -> system key (e.g., "NintendoDS")
    public Dictionary<string, string>? MediaAssignments { get; set; }

    // Auto-assignment options
    public bool AutoAssignByVolumeLabel { get; set; }
    public bool AutoAssignByMarkers { get; set; }

    // Marker filename -> system key
    public Dictionary<string, string>? MarkerRules { get; set; }

    // Volume label substring -> system key
    public Dictionary<string, string>? VolumeLabelRules { get; set; }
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

        s.AutoAssignByVolumeLabel = true;
        s.AutoAssignByMarkers = true;

        s.MarkerRules = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            { "TTMENU.DAT", "NintendoDS" }
        };

        s.VolumeLabelRules = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            { "NDS", "NintendoDS" },
            { "DS", "NintendoDS" },
            { "DSI", "NintendoDS" },
            { "GBA", "GameBoyAdvance" }
        };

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

    private static string NormalizeRoot(string mediaRoot)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(mediaRoot)) return mediaRoot ?? string.Empty;
            var root = Path.GetPathRoot(mediaRoot);
            return string.IsNullOrEmpty(root) ? mediaRoot : root;
        }
        catch { return mediaRoot ?? string.Empty; }
    }

    // Get assigned system for a specific media root (e.g., "E:\")
    public static string? GetAssignedSystemForRoot(string mediaRoot)
    {
        try
        {
            var s = Load();
            if (s.MediaAssignments == null) return null;
            var key = NormalizeRoot(mediaRoot);
            if (s.MediaAssignments.TryGetValue(key, out var sys))
                return string.IsNullOrWhiteSpace(sys) ? null : sys;

            // Also try a trimmed key without trailing separators
            var altKey = key.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            if (s.MediaAssignments.TryGetValue(altKey, out sys))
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

            var key = NormalizeRoot(mediaRoot);

            if (string.IsNullOrWhiteSpace(systemKey))
            {
                // remove assignment
                if (s.MediaAssignments.ContainsKey(key))
                    s.MediaAssignments.Remove(key);

                // also remove alt key form
                var altKey = key.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
                if (s.MediaAssignments.ContainsKey(altKey))
                    s.MediaAssignments.Remove(altKey);
            }
            else
            {
                s.MediaAssignments[key] = systemKey!;
            }

            Save(s);
        }
        catch { }
    }

    public static bool GetAutoAssignByVolumeLabel()
    {
        try { return Load().AutoAssignByVolumeLabel; } catch { return true; }
    }

    public static void SetAutoAssignByVolumeLabel(bool v)
    {
        try { var s = Load(); s.AutoAssignByVolumeLabel = v; Save(s); } catch { }
    }

    public static bool GetAutoAssignByMarkers()
    {
        try { return Load().AutoAssignByMarkers; } catch { return true; }
    }

    public static void SetAutoAssignByMarkers(bool v)
    {
        try { var s = Load(); s.AutoAssignByMarkers = v; Save(s); } catch { }
    }

    public static Dictionary<string, string> GetMarkerRules()
    {
        try { var s = Load(); return s.MarkerRules ?? new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase); } catch { return new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase); }
    }

    public static void SetMarkerRules(Dictionary<string, string> rules)
    {
        try { var s = Load(); s.MarkerRules = new Dictionary<string, string>(rules, StringComparer.OrdinalIgnoreCase); Save(s); } catch { }
    }

    public static Dictionary<string, string> GetVolumeLabelRules()
    {
        try { var s = Load(); return s.VolumeLabelRules ?? new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase); } catch { return new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase); }
    }

    public static void SetVolumeLabelRules(Dictionary<string, string> rules)
    {
        try { var s = Load(); s.VolumeLabelRules = new Dictionary<string, string>(rules, StringComparer.OrdinalIgnoreCase); Save(s); } catch { }
    }
}
