using System.Diagnostics;
namespace SpeedwayHandling;

internal sealed class Timing241
{
    internal static long Now => Stopwatch.GetTimestamp();
    public Dictionary<string, double> Seconds { get; } = new();
    public Dictionary<string, int> Calls { get; } = new();
    public int ForecastSteps { get; set; }
    internal void Add(string name, long origin)
    {
        double seconds = Stopwatch.GetElapsedTime(origin).TotalSeconds;
        Seconds[name] = Seconds.GetValueOrDefault(name) + seconds;
        Calls[name] = Calls.GetValueOrDefault(name) + 1;
    }
}
