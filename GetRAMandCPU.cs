using System.Diagnostics;

public class RAMandCPU
{
    public static string OutputDirectory => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "System Info");

    public static string CpuUsagePath => Path.Combine(OutputDirectory, "CPU Usage.txt");

    public bool isHighCpuUsage = false;

    public float GetCpuUsage()
    {
        using var cpuCounter = new PerformanceCounter(
            "Processor", "% Processor Time", "_Total", Environment.MachineName);

        cpuCounter.NextValue();
        Thread.Sleep(500);

        float cpuUsage = cpuCounter.NextValue();
        isHighCpuUsage = cpuUsage >= 90;
        return cpuUsage;
    }

    public float WriteCpuUsage(bool isRecheck = false)
    {
        float cpuUsage = GetCpuUsage();
        string filePath = CpuUsagePath;
        string readingType = isRecheck ? "High CPU recheck" : "Scheduled sample";
        Directory.CreateDirectory(OutputDirectory);
        int entryNumber = File.Exists(filePath)
            ? File.ReadLines(filePath).Count(line => !string.IsNullOrWhiteSpace(line)) + 1
            : 1;

        using var writer = new StreamWriter(filePath, append: true);
        if (isHighCpuUsage)
        {
            writer.WriteLine($"{entryNumber}. {DateTime.Now}: {readingType}: High CPU usage detected | CPU Usage: {cpuUsage:F1}%");
        }
        else
        {
            writer.WriteLine($"{entryNumber}. {DateTime.Now}: {readingType} | CPU Usage: {cpuUsage:F1}%");
        }

        return cpuUsage;
    }
}