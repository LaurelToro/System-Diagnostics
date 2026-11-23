using System;
using System.IO;
using System.Diagnostics;
using System.Threading;
using System.Globalization;

namespace GetSysInfo
{
    public class GetSys
    {
        public static void Main(string[] args)
        {
            Directory.CreateDirectory(RAMandCPU.OutputDirectory);
            string CpuUsagePath = RAMandCPU.CpuUsagePath;
            var cpuStats = new RAMandCPU();
            float cpuUsage;
            bool isRecheck = false;
            do
            {
                cpuUsage = cpuStats.WriteCpuUsage(isRecheck);

                if (cpuUsage >= 90)
                {
                    Console.WriteLine("CPU usage is high; checking again in 30 seconds.");
                    Thread.Sleep(TimeSpan.FromSeconds(30));
                    isRecheck = true;
                }
            }
            while (cpuUsage >= 90);

            int readingCount = File.ReadLines(CpuUsagePath)
                .Count(line => !string.IsNullOrWhiteSpace(line)
                    && !line.Contains("High CPU recheck", StringComparison.Ordinal));

            const int readingsPerReport = 30;
            if (readingCount < readingsPerReport)
            {
                return;
            }

            string reportTimestamp = DateTime.Now.ToString("yyyy-MM-dd HH-mm-ss", CultureInfo.InvariantCulture);
            string SystemInfoPath = Path.Combine(
                RAMandCPU.OutputDirectory,
                $"System Info {reportTimestamp}.txt");
            using (var writer = new StreamWriter(SystemInfoPath))
            {
                writer.WriteLine($"Report generated on: {DateTime.Now}");
                writer.WriteLine(new string('-', 40));
                GetSystemInfo(writer);
                GetUpTime(writer);
                GetDiskSpace(writer);
                float averageCpuUsage = CalculateCPUAverage(CpuUsagePath);
                writer.WriteLine($"Average CPU Usage: {averageCpuUsage:F1}%");
                writer.WriteLine("CPU Readings:");
                foreach (string line in File.ReadLines(CpuUsagePath))
                {
                    if (!string.IsNullOrWhiteSpace(line))
                    {
                        writer.WriteLine($"  {line}");
                    }
                }

                var highCpuLines = File.ReadLines(CpuUsagePath)
                .Where(line => line.Contains("High CPU usage detected", StringComparison.Ordinal))
                .ToList();
                writer.WriteLine("High CPU Usage Readings:");
                if (highCpuLines.Count == 0)
                {
                    writer.WriteLine("  None");
                }
                else
                {
                    foreach (string line in highCpuLines)
                    {
                        writer.WriteLine($"  {line}");
                    }
                }
            }

            string archivedCpuUsagePath = Path.Combine(
                RAMandCPU.OutputDirectory,
                $"CPU Usage {reportTimestamp}.txt");
            File.Move(CpuUsagePath, archivedCpuUsagePath);
            Console.WriteLine($"System report saved to: {SystemInfoPath}");
        }
        public static void GetSystemInfo(StreamWriter writer)
        {
            writer.WriteLine($"Operating System: {Environment.OSVersion}");
            writer.WriteLine($"Machine Name: {Environment.MachineName}");
            writer.WriteLine($"User Name: {Environment.UserName}");
            writer.WriteLine($"Processor Count: {Environment.ProcessorCount}");
            writer.WriteLine($"System Directory: {Environment.SystemDirectory}");
        }
        public static void GetUpTime(StreamWriter writer)
        {
            long Seconds = Environment.TickCount64/1000;
            long Minutes = Seconds / 60;
            long Hours = Minutes / 60;
            long Days = Hours / 24;
            writer.WriteLine($"System Uptime: {Days} days, {Hours % 24} hours, {Minutes % 60} minutes, {Seconds % 60} seconds");
        }
        public static void GetDiskSpace(StreamWriter writer)
        {
            DriveInfo[] drives = DriveInfo.GetDrives();
            foreach (DriveInfo drive in drives)
            {
                if (drive.IsReady)
                {
                    writer.WriteLine($"Drive {drive.Name}:");
                    writer.WriteLine($"  Total Size: {drive.TotalSize / (1024 * 1024 * 1024)} GB");
                    writer.WriteLine($"  Free Space: {drive.TotalFreeSpace / (1024 * 1024 * 1024)} GB");
                    writer.WriteLine($"  Used Space: {(drive.TotalSize - drive.TotalFreeSpace) / (1024 * 1024 * 1024)} GB");
                }
            }
        }
        private static float CalculateCPUAverage(string filePath)
{
    const string marker = "CPU Usage: ";
    if (!File.Exists(filePath))
    {
        return 0f;
    }
    var usages = new List<float>();
    foreach (string line in File.ReadLines(filePath))
    {
        int markerIndex = line.LastIndexOf(marker, StringComparison.Ordinal);
        if (markerIndex < 0)
        {
            continue;
        }

        string value = line[(markerIndex + marker.Length)..]
            .Trim()
            .TrimEnd('%')
            .Trim();

        if (float.TryParse(value, NumberStyles.Float, CultureInfo.CurrentCulture, out float usage))
        {
            usages.Add(usage);
        }
    }
    return usages.Count == 0 ? 0f : usages.Average();
}

    }
}