using System.Diagnostics;
using CsvHelper;
using System.Globalization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

var filePath = Path.Combine(AppContext.BaseDirectory, "Dataset.csv");
Console.WriteLine($"File path: {filePath}");


// 1️ API TEST - REST API Returning Data
app.MapGet("/data", async () =>
{
    var stopwatch = Stopwatch.StartNew();
    double memoryBefore = GetMemoryUsageMB();

    var filePath = Path.Combine(AppContext.BaseDirectory, "Dataset.csv");
    var data = await LoadAndFilterCsvAsync(filePath, "income_after_tax", 50000);

    stopwatch.Stop();
    double memoryAfter = GetMemoryUsageMB();
    double cpuUsage = GetCpuUsagePercentage();

    return Results.Json(new
    {
        Antal_Produkter = data.Count,
        Total_tid_sekunder = stopwatch.Elapsed.TotalSeconds,
        CPU_udnyttelse_procent = cpuUsage,
        Memory_foer_MB = memoryBefore,
        Memory_efter_MB = memoryAfter
    });
});

// 2️ DATABEHANDLING - Load & Filter CSV
static async Task<List<Dictionary<string, object>>> LoadAndFilterCsvAsync(string filePath, string column, double threshold)
{
    using var reader = new StreamReader(filePath);
    using var csv = new CsvReader(reader, CultureInfo.InvariantCulture);
    var records = new List<Dictionary<string, object>>();

    await foreach (var record in csv.GetRecordsAsync<Dictionary<string, object>>())
    {
        if (record.ContainsKey(column) && double.TryParse(record[column]?.ToString(), out var value) && value > threshold)
        {
            records.Add(record);
        }
    }

    return records;
}

// 3️ ALGORITHM TEST - Quicksort
static List<int> Quicksort(List<int> arr)
{
    if (arr.Count <= 1)
        return arr;

    var pivot = arr[arr.Count / 2];
    var left = arr.Where(x => x < pivot).ToList();
    var middle = arr.Where(x => x == pivot).ToList();
    var right = arr.Where(x => x > pivot).ToList();

    return Quicksort(left).Concat(middle).Concat(Quicksort(right)).ToList();
}

// 4️ MEMORY & SPEED TEST - Generate large dataset
static (double avg, double memoryUsedMB, double timeElapsedSec) MemorySpeedTest()
{
    var stopwatch = Stopwatch.StartNew();
    var random = new Random();
    var data = Enumerable.Range(0, 10_000_000).Select(_ => random.Next(1, 1_000_000)).ToList();
    var avg = data.Average();
    stopwatch.Stop();

    var memoryUsed = GetMemoryUsageMB();
    return (avg, memoryUsed, stopwatch.Elapsed.TotalSeconds);
}

// 5️ BENCHMARK TEST
app.MapGet("/benchmark", () =>
{
    // Algorithm Test - Quicksort
    var random = new Random();
    var testArray = Enumerable.Range(0, 100_000).Select(_ => random.Next(1, 100000)).ToList();

    var stopwatch = Stopwatch.StartNew();
    double memoryBefore = GetMemoryUsageMB();

    var sortedArray = Quicksort(testArray);

    stopwatch.Stop();
    double memoryAfter = GetMemoryUsageMB();
    double cpuUsage = GetCpuUsagePercentage();

    // Memory & Speed Test
    var (avg, memoryUsed, timeElapsed) = MemorySpeedTest();

    return Results.Json(new
    {
        Antal_Produkter = testArray.Count,
        Total_tid_sekunder = stopwatch.Elapsed.TotalSeconds,
        CPU_udnyttelse_procent = cpuUsage,
        Memory_foer_MB = memoryBefore,
        Memory_efter_MB = memoryAfter
    });
});

// Helper Function - Get Memory Usage in MB
static double GetMemoryUsageMB()
{
    return Process.GetCurrentProcess().WorkingSet64 / (1024.0 * 1024.0);
}

// Helper Function - Get CPU Usage Percentage
static double GetCpuUsagePercentage()
{
    var cpuCounter = new PerformanceCounter("Processor", "% Processor Time", "_Total");
    cpuCounter.NextValue();
    Task.Delay(500).Wait(); // Small delay for accurate measurement
    return cpuCounter.NextValue();
}

// Start API Server
app.Run();