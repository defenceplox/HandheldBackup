using System;
using System.Collections.Generic;
using System.Text;

public class BackupLog
{
    public Dictionary<string, DateTime> LastBackups { get; set; } = new();
}