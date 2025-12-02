using System;
using System.Collections.Generic;
using System.Text;

public interface IMediaSource
{
    string Name { get; }
    string VolumeLabel { get; }
    string SaveFolder { get; }
    string[] GetSaveFiles();
    string? GetRootPath();
    string? HumanName { get; }
}