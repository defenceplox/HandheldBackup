using System;

namespace GBACartBackup
{
    internal class MediaRegistry
    {
        internal IMediaSource? GetDefaultSource()
        {
            try
            {
                var gba = new GBACartSource();
                if (gba.GetRootPath() != null)
                    return gba;

                // Fallback to generic removable media detection
                return new GenericMediaSource();
            }
            catch
            {
                return new GenericMediaSource();
            }
        }
    }
}
