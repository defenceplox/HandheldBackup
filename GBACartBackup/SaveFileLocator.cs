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
            return systemTypeString?.ToLower() switch
            {
                "game boy advance" => SystemType.GameBoyAdvance,
                "nintendo ds" => SystemType.NintendoDS,
                "game boy color" => SystemType.GameBoyColor,
                "game boy" => SystemType.GameBoy,
                "nintendo 64" => SystemType.Nintendo64,
                "snes" => SystemType.SNES,
                "nes" => SystemType.NES,
                "ps vita" => SystemType.PSVita,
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

        /// <summary>
        /// Nintendo DS saves - typically .sav files in root or /Saves folder
        /// Also checks for flashcart structures (TTMENU.DAT, etc)
        /// This version also consults user-configured default save paths from settings.
        /// </summary>
        private static string[] FindDSSaves(string rootPath)
        {
            var results = new List<string>();

            try
            {
                // Check user-configured default path first (relative to root)
                try
                {
                    var configured = SettingsManager.GetDefaultSavePathFor("NintendoDS");
                    if (!string.IsNullOrWhiteSpace(configured))
                    {
                        var cfgPath = Path.Combine(rootPath, configured);
                        if (Directory.Exists(cfgPath))
                        {
                            results.AddRange(Directory.GetFiles(cfgPath, "*.sav", SearchOption.TopDirectoryOnly));
                            results.AddRange(Directory.GetFiles(cfgPath, "*.dsv", SearchOption.TopDirectoryOnly));
                            results.AddRange(Directory.GetFiles(cfgPath, "*.nds", SearchOption.TopDirectoryOnly));
                        }
                    }
                }
                catch { }

                // Direct .sav, .dsv, .nds files in root
                results.AddRange(Directory.GetFiles(rootPath, "*.sav", SearchOption.TopDirectoryOnly));
                results.AddRange(Directory.GetFiles(rootPath, "*.dsv", SearchOption.TopDirectoryOnly));
                results.AddRange(Directory.GetFiles(rootPath, "*.nds", SearchOption.TopDirectoryOnly));

                // Check for common DS flashcart folders
                var savesDirs = new[] { "Saves", "saves", "SAVES", "roms", "ROMS", "games", "GAMES" };
                foreach (var dir in savesDirs)
                {
                    var path = Path.Combine(rootPath, dir);
                    if (Directory.Exists(path))
                    {
                        results.AddRange(Directory.GetFiles(path, "*.sav", SearchOption.TopDirectoryOnly));
                        results.AddRange(Directory.GetFiles(path, "*.dsv", SearchOption.TopDirectoryOnly));
                    }
                }

                // Check for TTMENU.DAT and related flashcart files
                var ttmenuPath = Path.Combine(rootPath, "TTMENU.DAT");
                if (File.Exists(ttmenuPath))
                    results.Add(ttmenuPath);
            }
            catch { }

            return results.Distinct().ToArray();
        }

        /// <summary>
        /// Game Boy Advance saves - typically .sav files in /SAVEGAME or root
        /// </summary>
        private static string[] FindGBASaves(string rootPath)
        {
            var results = new List<string>();

            try
            {
                // Check SAVEGAME folder first
                var savegameDir = Path.Combine(rootPath, "SAVEGAME");
                if (Directory.Exists(savegameDir))
                {
                    results.AddRange(Directory.GetFiles(savegameDir, "*.sav", SearchOption.TopDirectoryOnly));
                }

                // Check root
                results.AddRange(Directory.GetFiles(rootPath, "*.sav", SearchOption.TopDirectoryOnly));
                results.AddRange(Directory.GetFiles(rootPath, "*.srm", SearchOption.TopDirectoryOnly));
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
                // PS Vita AppData location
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

                // Check for VPK files (game packages)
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
                    if (Directory.Exists(path))
                    {
                        results.AddRange(Directory.GetFiles(path, "*.*", SearchOption.AllDirectories)
                            .Where(f => IsSaveFile(f)));
                    }
                }

                // Direct .sav, .psv files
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
