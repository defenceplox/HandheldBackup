using System;
using System.IO;
using System.Linq;

namespace GBACartBackup
{
    internal class GenericMediaSource : IMediaSource
    {
        private readonly string? root;
        private readonly string? label;
        private SaveFileLocator.SystemType systemType;

        public GenericMediaSource() 
        {
            systemType = SaveFileLocator.SystemType.Unknown;
        }

        public GenericMediaSource(string rootPath, string? volumeLabel)
        {
            root = rootPath?.TrimEnd(Path.DirectorySeparatorChar);
            label = volumeLabel;
            systemType = SaveFileLocator.SystemType.Unknown;
        }

        /// <summary>
        /// Create a GenericMediaSource with knowledge of the system type
        /// </summary>
        public GenericMediaSource(string rootPath, string? systemTypeString, string? volumeLabel)
        {
            root = rootPath?.TrimEnd(Path.DirectorySeparatorChar);
            label = volumeLabel;
            systemType = SaveFileLocator.ParseSystemType(systemTypeString);
        }

        public string Name => "Removable Media";
        public string VolumeLabel
        {
            get
            {
                try
                {
                    if (!string.IsNullOrEmpty(label)) return label!;
                    var r = GetRootPath();
                    if (r == null) return string.Empty;
                    var drive = new DriveInfo(Path.GetPathRoot(r) ?? r);
                    return drive.IsReady ? drive.VolumeLabel : string.Empty;
                }
                catch { return string.Empty; }
            }
        }

        public string SaveFolder => string.Empty;
        public string? HumanName => string.IsNullOrEmpty(VolumeLabel) ? Name : VolumeLabel;

        public string? GetRootPath()
        {
            try
            {
                if (!string.IsNullOrEmpty(root))
                {
                    return Directory.Exists(root) ? root : null;
                }

                var drives = DriveInfo.GetDrives().Where(d => d.IsReady && d.DriveType == DriveType.Removable).ToList();

                // Prefer a specific drive letter (E:) when present, as many users' cards mount there
                var preferredLetter = "E:";
                var preferred = drives.FirstOrDefault(d => string.Equals(Path.GetPathRoot(d.RootDirectory.FullName)?.TrimEnd(Path.DirectorySeparatorChar), preferredLetter, StringComparison.OrdinalIgnoreCase));
                if (preferred != null)
                {
                    try { return preferred.RootDirectory.FullName; } catch { }
                }

                // Prefer common volume label like MULTIBOOT if present
                var preferredLabel = "MULTIBOOT";
                var byLabel = drives.FirstOrDefault(d => string.Equals(d.VolumeLabel, preferredLabel, StringComparison.OrdinalIgnoreCase));
                if (byLabel != null)
                {
                    try { return byLabel.RootDirectory.FullName; } catch { }
                }

                // Fallback: return the first removable drive
                foreach (var d in drives)
                {
                    try { return d.RootDirectory.FullName; } catch { }
                }
                return null;
            }
            catch { return null; }
        }

        public string[] GetSaveFiles()
        {
            var r = GetRootPath();
            if (r == null) return Array.Empty<string>();

            try
            {
                // If we know the system type, use specialized save file locator
                if (systemType != SaveFileLocator.SystemType.Unknown)
                {
                    return SaveFileLocator.FindSaveFiles(r, systemType);
                }

                // Try to determine from persisted assignments if available
                try
                {
                    var assigned = SettingsManager.GetAssignedSystemForRoot(r);
                    if (!string.IsNullOrEmpty(assigned))
                    {
                        var parsed = SaveFileLocator.ParseSystemType(assigned);
                        if (parsed != SaveFileLocator.SystemType.Unknown)
                        {
                            systemType = parsed;
                            return SaveFileLocator.FindSaveFiles(r, systemType);
                        }
                    }
                }
                catch { }

                // Fallback: return top-level files
                return Directory.GetFiles(r, "*.*", SearchOption.TopDirectoryOnly);
            }
            catch { return Array.Empty<string>(); }
        }
    }
}
