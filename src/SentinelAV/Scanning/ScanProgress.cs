namespace SentinelAV.Scanning;

public record ScanProgress(int FilesScanned, int ThreatsFound, string CurrentFile);
