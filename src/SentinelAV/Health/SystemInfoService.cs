using System.IO;
using System.Runtime.InteropServices;

namespace SentinelAV.Health;

public record DiskInfo(string Name, string Format, long TotalBytes, long FreeBytes)
{
    public double UsedPercent => TotalBytes == 0 ? 0 : 100.0 * (TotalBytes - FreeBytes) / TotalBytes;
}

public record MemoryInfo(ulong TotalBytes, ulong AvailableBytes, uint LoadPercent);

/// <summary>Disk, CPU and memory metrics via BCL + Win32.</summary>
public class SystemInfoService
{
    public List<DiskInfo> GetDisks() =>
        DriveInfo.GetDrives()
            .Where(d => d.DriveType == DriveType.Fixed && d.IsReady)
            .Select(d => new DiskInfo(d.Name, d.DriveFormat, d.TotalSize, d.AvailableFreeSpace))
            .ToList();

    public MemoryInfo GetMemory()
    {
        var status = new MEMORYSTATUSEX { dwLength = (uint)Marshal.SizeOf<MEMORYSTATUSEX>() };
        if (!GlobalMemoryStatusEx(ref status))
            throw new InvalidOperationException("GlobalMemoryStatusEx failed.");
        return new MemoryInfo(status.ullTotalPhys, status.ullAvailPhys, status.dwMemoryLoad);
    }

    /// <summary>Samples total CPU usage (%) over the given interval.</summary>
    public async Task<double> GetCpuUsageAsync(int sampleMs = 500)
    {
        if (!GetSystemTimes(out var i1, out var k1, out var u1)) return 0;
        await Task.Delay(sampleMs);
        if (!GetSystemTimes(out var i2, out var k2, out var u2)) return 0;

        ulong idle = ToUlong(i2) - ToUlong(i1);
        ulong kernel = ToUlong(k2) - ToUlong(k1); // kernel includes idle
        ulong user = ToUlong(u2) - ToUlong(u1);
        ulong total = kernel + user;
        return total == 0 ? 0 : 100.0 * (total - idle) / total;
    }

    private static ulong ToUlong(FILETIME t) => ((ulong)t.High << 32) | t.Low;

    [StructLayout(LayoutKind.Sequential)]
    private struct FILETIME { public uint Low; public uint High; }

    [StructLayout(LayoutKind.Sequential)]
    private struct MEMORYSTATUSEX
    {
        public uint dwLength;
        public uint dwMemoryLoad;
        public ulong ullTotalPhys, ullAvailPhys, ullTotalPageFile,
                     ullAvailPageFile, ullTotalVirtual, ullAvailVirtual, ullAvailExtendedVirtual;
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool GlobalMemoryStatusEx(ref MEMORYSTATUSEX lpBuffer);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool GetSystemTimes(out FILETIME idle, out FILETIME kernel, out FILETIME user);
}
