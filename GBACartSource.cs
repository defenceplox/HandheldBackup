using System;
using System.Collections.Generic;
using System.Text;

using System.IO;
using System.Linq;

public class GBACartSource : IMediaSource
{
    public string Name => "Game Boy Advance Cart";
    public string VolumeLabel => "GBACART";
    public string SaveFolder => "SAVEGAME";

    // Provide a human-friendly name for display
    public string? HumanName => Name;

    public string? GetRootPath()
    {
        try
        {
            var drives = DriveInfo.GetDrives().Where(d => d.IsReady).ToList();

            // 1) ONLY accept drives with the exact volume label and the expected save folder
            // This is the primary criterion for a GBA cart - be strict here
            foreach (var drive in drives)
            {
                try
                {
                    if (drive.VolumeLabel.Equals(VolumeLabel, StringComparison.OrdinalIgnoreCase))
                    {
                        var root = drive.RootDirectory.FullName;
                        if (Directory.Exists(Path.Combine(root, SaveFolder)))
                            return root;
                    }
                }
                catch { }
            }

            // For GBA carts, we don't want to fall back to generic detection
            // as this causes SD cards to be incorrectly identified
            return null;
        }
        catch
        {
            return null;
        }
    }

    public string[] GetSaveFiles()
    {
        var root = GetRootPath();
        if (root == null) return Array.Empty<string>();

        var path = Path.Combine(root, SaveFolder);
        if (!Directory.Exists(path))
        {
            return Array.Empty<string>();
        }

        try
        {
            return Directory.GetFiles(path, "*.sav", SearchOption.TopDirectoryOnly);
        }
        catch { return Array.Empty<string>(); }
    }
}