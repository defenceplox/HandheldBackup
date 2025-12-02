using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace GBACartBackup
{
    /// <summary>
    /// Locates save files based on the system type they come from.
    /// Different handheld systems store saves in different locations on their memory cards/SD cards.
    /// </summary>
    public class SaveFileLocator
    {
        public enum SystemType
        {
            GameBoyAdvance,
            NintendoDS,
            GameBoyColor,
            GameBoy,
            Nintendo64,
            SNES,
            NES,
            PSVita,
            PSP,
            Switch,
            Unknown
        }

        /// <summary>
        /// Maps system type strings from the dialog to enum values
        /// </summary>
        public static SystemType ParseSystemType(string? systemTypeString)
        {
            if (string.IsNullOrWhiteSpace(systemTypeString))
                return SystemType.Unknown;

            // Normalize: lower-case, remove spaces, hyphens and underscores
            var normalized = new string(systemTypeString.ToLower().Where(c => !char.IsWhiteSpace(c) && c != '-' && c != '_').ToArray());

            return normalized switch
            {
                "gameboyadvance" => SystemType.GameBoyAdvance,
                "gba" => SystemType.GameBoyAdvance,
                "nintendods" => SystemType.NintendoDS,
                "nds" => SystemType.NintendoDS,
                "nintendodsi" => SystemType.NintendoDS,
                "dsi" => SystemType.NintendoDS,
                "gameboycolor" => SystemType.GameBoyColor,
                "gbc" => SystemType.GameBoyColor,
                "gameboy" => SystemType.GameBoy,
                "nintendo64" => SystemType.Nintendo64,
                "n64" => SystemType.Nintendo64,
                "snes" => SystemType.SNES,
                "nes" => SystemType.NES,
                "psvita" => SystemType.PSVita,
                "psp" => SystemType.PSP,
                "switch" => SystemType.Switch,
                _ => SystemType.Unknown
            };
        }

        /// <summary>
        /// Finds save files for a specific system type on the given root path
        /// </summary>
        public static string[] FindSaveFiles(string rootPath, SystemType system)
        {
            try
            {
                if (!Directory.Exists(rootPath))
                    return Array.Empty<string>();

                return system switch
                {
                    SystemType.NintendoDS => FindDSSaves(rootPath),
                    SystemType.GameBoyAdvance => FindGBASaves(rootPath),
                    SystemType.PSVita => FindPSVitaSaves(rootPath),
                    SystemType.PSP => FindPSPSaves(rootPath),
                    SystemType.Switch => FindSwitchSaves(rootPath),
                    SystemType.Nintendo64 => FindN64Saves(rootPath),
                    SystemType.SNES => FindSNESSaves(rootPath),
                    SystemType.GameBoyColor => FindGBCSaves(rootPath),
                    SystemType.GameBoy => FindGBSaves(rootPath),
                    SystemType.NES => FindNESSaves(rootPath),
                    _ => FindGenericSaves(rootPath)
                };
            }
            catch
            {
                return Array.Empty<string>();
            }
        }

        private static string? FindConfiguredDirectory(string rootPath, string relPath)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(relPath)) return null;

                // Try direct combine first
                var cfgPath = Path.Combine(rootPath, relPath);
                if (Directory.Exists(cfgPath)) return cfgPath;

                // Normalize separators and relative path
                var relNormalized = relPath.TrimStart(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
                    .Replace(Path.AltDirectorySeparatorChar, Path.DirectorySeparatorChar)
                    .TrimEnd(Path.DirectorySeparatorChar);

                // Search all directories and find one whose relative path ends with the configured relative path (case-insensitive)
                foreach (var dir in Directory.EnumerateDirectories(rootPath, "*", SearchOption.AllDirectories))
                {
                    try
                    {
                        var rel = Path.GetRelativePath(rootPath, dir)
                            .Replace(Path.AltDirectorySeparatorChar, Path.DirectorySeparatorChar)
                            .TrimEnd(Path.DirectorySeparatorChar);

                        if (rel.EndsWith(relNormalized, StringComparison.OrdinalIgnoreCase))
                            return dir;
                    }
                    catch { }
                }
            }
            catch { }

            return null;
        }

        private static IEnumerable<string> SearchConfiguredRelativeRecursive(string rootPath, string relPath, string[] patterns)
        {
            var results = new List<string>();
            try
            {
                var cfgDir = FindConfiguredDirectory(rootPath, relPath);
                if (string.IsNullOrEmpty(cfgDir)) return results;
                foreach (var p in patterns)
                {
                    results.AddRange(Directory.GetFiles(cfgDir, p, SearchOption.AllDirectories));
                }
            }
            catch { }
            return results;
        }

        /// <summary>
        /// Nintendo DS saves - typically .sav files in root or /Saves folder
        /// Also checks for flashcart structures (TTMENU.DAT, etc)
        /// This version also consults user-configured default save paths from settings and searches recursively.
        /// </summary>
        private static string[] FindDSSaves(string rootPath)
        {
            var results = new List<string>();

            try
            {
                // Prefer user-configured default path if it yields results
                try
                {
                    var configured = SettingsManager.GetDefaultSavePathFor("NintendoDS");
                    if (!string.IsNullOrWhiteSpace(configured))
                    {
                        var cfgResults = SearchConfiguredRelativeRecursive(rootPath, configured, new[] { "*.sav", "*.dsv", "*.nds" }).ToList();
                        if (cfgResults.Count > 0)
                            return cfgResults.Distinct().ToArray();
                    }
                }
                catch { }

                // Direct .sav, .dsv, .nds files in root
                results.AddRange(Directory.GetFiles(rootPath, "*.sav", SearchOption.TopDirectoryOnly));
                results.AddRange(Directory.GetFiles(rootPath, "*.dsv", SearchOption.TopDirectoryOnly));
                results.AddRange(Directory.GetFiles(rootPath, "*.nds", SearchOption.TopDirectoryOnly));

                // Check for common DS flashcart folders (top-level)
                var savesDirs = new[] { "Saves", "saves", "SAVES", "roms", "ROMS", "games", "GAMES" };
                foreach (var dir in savesDirs)
                {
                    var path = Path.Combine(rootPath, dir);
                    if (Directory.Exists(path))
                    {
                        results.AddRange(Directory.GetFiles(path, "*.sav", SearchOption.AllDirectories));
                        results.AddRange(Directory.GetFiles(path, "*.dsv", SearchOption.AllDirectories));
                    }
                }

                // Check for TTMENU.DAT and related flashcart file presence
                var ttmenuPath = Path.Combine(rootPath, "TTMENU.DAT");
                if (File.Exists(ttmenuPath))
                    results.Add(ttmenuPath);

                // Fallback: recursive search for .sav
                results.AddRange(Directory.GetFiles(rootPath, "*.sav", SearchOption.AllDirectories));
            }
            catch { }

            return results.Distinct().ToArray();
        }

        /// <summary>
        /// Game Boy Advance saves - typically .sav files in /SAVEGAME or root
        /// This version will also check configured default path recursively.
        /// </summary>
        private static string[] FindGBASaves(string rootPath)
        {
            var results = new List<string>();

            try
            {
                // Prefer configured path
                try
                {
                    var configured = SettingsManager.GetDefaultSavePathFor("GameBoyAdvance");
                    if (!string.IsNullOrWhiteSpace(configured))
                    {
                        var cfg = SearchConfiguredRelativeRecursive(rootPath, configured, new[] { "*.sav", "*.srm" });
                        if (cfg.Any()) return cfg.Distinct().ToArray();
                    }
                }
                catch { }

                // Check common SAVEGAME folder
                var savegameDir = Path.Combine(rootPath, "SAVEGAME");
                if (Directory.Exists(savegameDir)) results.AddRange(Directory.GetFiles(savegameDir, "*.sav", SearchOption.TopDirectoryOnly));

                // Root
                results.AddRange(Directory.GetFiles(rootPath, "*.sav", SearchOption.TopDirectoryOnly));
                results.AddRange(Directory.GetFiles(rootPath, "*.srm", SearchOption.TopDirectoryOnly));

                // Fallback recursive
                results.AddRange(Directory.GetFiles(rootPath, "*.sav", SearchOption.AllDirectories));
            }
            catch { }

            return results.Distinct().ToArray();
        }

        /// <summary>
        /// PS Vita saves - typically in /ux0:app/ or /ux0:user/
        /// </summary>
        private static string[] FindPSVitaSaves(string rootPath)
        {
            var results = new List<string>();

            try
            {
                var appDataDirs = new[] { "ux0:app", "ux0:user", "ur0:app", "app", "user", "APP" };
                foreach (var dir in appDataDirs)
                {
                    var path = Path.Combine(rootPath, dir);
                    if (Directory.Exists(path))
                    {
                        results.AddRange(Directory.GetFiles(path, "*.bin", SearchOption.AllDirectories));
                        results.AddRange(Directory.GetFiles(path, "*.dat", SearchOption.AllDirectories));
                    }
                }

                results.AddRange(Directory.GetFiles(rootPath, "*.vpk", SearchOption.AllDirectories));
            }
            catch { }

            return results.Distinct().ToArray();
        }

        /// <summary>
        /// PSP saves - typically .sav files in /PSP/SAVEDATA/ or /SAVEDATA/
        /// </summary>
        private static string[] FindPSPSaves(string rootPath)
        {
            var results = new List<string>();

            try
            {
                var savedataDirs = new[] { "PSP/SAVEDATA", "SAVEDATA", "PSP", "psp" };
                foreach (var dir in savedataDirs)
                {
                    var path = Path.Combine(rootPath, dir);
                    if (Directory.Exists(path)) results.AddRange(Directory.GetFiles(path, "*.*", SearchOption.AllDirectories).Where(f => IsSaveFile(f)));
                }

                results.AddRange(Directory.GetFiles(rootPath, "*.sav", SearchOption.TopDirectoryOnly));
                results.AddRange(Directory.GetFiles(rootPath, "*.psv", SearchOption.TopDirectoryOnly));
            }
            catch { }

            return results.Distinct().ToArray();
        }

        /// <summary>
        /// Nintendo Switch saves - typically in /Nintendo/backup/ or app-specific folders
        /// </summary>
        private static string[] FindSwitchSaves(string rootPath)
        {
            var results = new List<string>();

            try
            {
                var switchDirs = new[] { "Nintendo", "NINTENDO", "backup", "BACKUP" };
                foreach (var dir in switchDirs)
                {
                    var path = Path.Combine(rootPath, dir);
                    if (Directory.Exists(path))
                    {
                        results.AddRange(Directory.GetFiles(path, "*.nca", SearchOption.AllDirectories));
                        results.AddRange(Directory.GetFiles(path, "*.nso", SearchOption.AllDirectories));
                    }
                }
            }
            catch { }

            return results.Distinct().ToArray();
        }

        /// <summary>
        /// N64 saves - typically .sav, .srm, or .eep files
        /// </summary>
        private static string[] FindN64Saves(string rootPath)
        {
            var results = new List<string>();

            try
            {
                results.AddRange(Directory.GetFiles(rootPath, "*.sav", SearchOption.AllDirectories));
                results.AddRange(Directory.GetFiles(rootPath, "*.srm", SearchOption.AllDirectories));
                results.AddRange(Directory.GetFiles(rootPath, "*.eep", SearchOption.AllDirectories));
                results.AddRange(Directory.GetFiles(rootPath, "*.z64", SearchOption.AllDirectories));
                results.AddRange(Directory.GetFiles(rootPath, "*.n64", SearchOption.AllDirectories));
            }
            catch { }

            return results.Distinct().ToArray();
        }

        /// <summary>
        /// SNES saves - typically .sav, .srm files
        /// </summary>
        private static string[] FindSNESSaves(string rootPath)
        {
            var results = new List<string>();

            try
            {
                results.AddRange(Directory.GetFiles(rootPath, "*.sav", SearchOption.AllDirectories));
                results.AddRange(Directory.GetFiles(rootPath, "*.srm", SearchOption.AllDirectories));
            }
            catch { }

            return results.Distinct().ToArray();
        }

        /// <summary>
        /// Game Boy Color saves - typically .sav files
        /// </summary>
        private static string[] FindGBCSaves(string rootPath)
        {
            var results = new List<string>();

            try
            {
                results.AddRange(Directory.GetFiles(rootPath, "*.sav", SearchOption.AllDirectories));
                results.AddRange(Directory.GetFiles(rootPath, "*.srm", SearchOption.AllDirectories));
            }
            catch { }

            return results.Distinct().ToArray();
        }

        /// <summary>
        /// Game Boy saves - typically .sav files
        /// </summary>
        private static string[] FindGBSaves(string rootPath)
        {
            var results = new List<string>();

            try
            {
                results.AddRange(Directory.GetFiles(rootPath, "*.sav", SearchOption.AllDirectories));
                results.AddRange(Directory.GetFiles(rootPath, "*.srm", SearchOption.AllDirectories));
            }
            catch { }

            return results.Distinct().ToArray();
        }

        /// <summary>
        /// NES saves - typically .sav, .nes files
        /// </summary>
        private static string[] FindNESSaves(string rootPath)
        {
            var results = new List<string>();

            try
            {
                results.AddRange(Directory.GetFiles(rootPath, "*.sav", SearchOption.AllDirectories));
                results.AddRange(Directory.GetFiles(rootPath, "*.nes", SearchOption.AllDirectories));
                results.AddRange(Directory.GetFiles(rootPath, "*.fds", SearchOption.AllDirectories));
            }
            catch { }

            return results.Distinct().ToArray();
        }

        /// <summary>
        /// Generic save file search - looks for common save file extensions
        /// </summary>
        private static string[] FindGenericSaves(string rootPath)
        {
            var results = new List<string>();
            var extensions = new[] { "*.sav", "*.srm", "*.dat", "*.bin", "*.nds", "*.dsv" };

            try
            {
                foreach (var ext in extensions)
                {
                    results.AddRange(Directory.GetFiles(rootPath, ext, SearchOption.AllDirectories));
                }
            }
            catch { }

            return results.Distinct().ToArray();
        }

        /// <summary>
        /// Determines if a file is likely a save file based on extension and size
        /// </summary>
        private static bool IsSaveFile(string filePath)
        {
            try
            {
                var ext = Path.GetExtension(filePath).ToLower();
                var saveExtensions = new[] { ".sav", ".srm", ".dat", ".bin", ".psv", ".eep", ".dsv" };

                if (saveExtensions.Contains(ext))
                    return true;

                // Fallback: check if file size is reasonable for a save (typically < 1MB but can be larger)
                var info = new FileInfo(filePath);
                return info.Length > 0 && info.Length < 100 * 1024 * 1024; // Less than 100MB
            }
            catch
            {
                return false;
            }
        }
    }
}
