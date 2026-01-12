// -------------------------------------------------------------------------------------------------
// Copyright (c) Ignixa Contributors. All rights reserved.
// Licensed under the MIT License. See LICENSE in the repo root for license information.
// -------------------------------------------------------------------------------------------------

// Ported from Test.Fhir.R5.FhirPath.Validator\TestCaseResultOutputFile.cs
// Utility for outputting test results to files for analysis

using System.Text.Json;
using System.Text.Json.Serialization;

namespace Tests.Ignixa.FhirPath.Validator.Common;

/// <summary>
/// Utility class for writing test case results to output files.
/// Useful for generating test reports and analyzing validation results.
/// </summary>
public static class TestCaseResultOutputFile
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    /// <summary>
    /// Writes a collection of test results to a JSON file.
    /// </summary>
    /// <param name="results">The test results to write.</param>
    /// <param name="filePath">The output file path.</param>
    public static void WriteToJson(IEnumerable<TestCaseResult> results, string filePath)
    {
        var json = JsonSerializer.Serialize(results, JsonOptions);
        File.WriteAllText(filePath, json);
    }

    /// <summary>
    /// Writes test results to a CSV file.
    /// </summary>
    /// <param name="results">The test results to write.</param>
    /// <param name="filePath">The output file path.</param>
    public static void WriteToCsv(IEnumerable<TestCaseResult> results, string filePath)
    {
        using var writer = new StreamWriter(filePath);

        // Write header
        writer.WriteLine("Key,ContextPath,Expression,Passed,Valid,InferredTypes,Errors,ExecutionMs,Notes");

        foreach (var result in results)
        {
            var key = EscapeCsv(result.TestCase?.Key ?? "");
            var context = EscapeCsv(result.TestCase?.ContextPath ?? "");
            var expression = EscapeCsv(result.TestCase?.Expression ?? "");
            var passed = result.Passed;
            var valid = result.ExpressionValid;
            var types = EscapeCsv(string.Join("; ", result.InferredTypes));
            var errors = EscapeCsv(string.Join("; ", result.Errors));
            var executionMs = result.ExecutionTimeMs;
            var notes = EscapeCsv(result.Notes ?? "");

            writer.WriteLine($"{key},{context},{expression},{passed},{valid},{types},{errors},{executionMs},{notes}");
        }
    }

    /// <summary>
    /// Writes a summary report to a text file.
    /// </summary>
    /// <param name="results">The test results to summarize.</param>
    /// <param name="filePath">The output file path.</param>
    public static void WriteSummary(IEnumerable<TestCaseResult> results, string filePath)
    {
        var resultList = results.ToList();
        using var writer = new StreamWriter(filePath);

        writer.WriteLine("FhirPath Validator Test Results Summary");
        writer.WriteLine("========================================");
        writer.WriteLine($"Generated: {DateTime.UtcNow:yyyy-MM-dd HH:mm:ss} UTC");
        writer.WriteLine();

        // Overall statistics
        var total = resultList.Count;
        var passed = resultList.Count(r => r.Passed);
        var failed = total - passed;
        var valid = resultList.Count(r => r.ExpressionValid);
        var invalid = total - valid;

        writer.WriteLine("Overall Statistics:");
        writer.WriteLine($"  Total Tests: {total}");
        writer.WriteLine($"  Passed: {passed} ({100.0 * passed / total:F1}%)");
        writer.WriteLine($"  Failed: {failed} ({100.0 * failed / total:F1}%)");
        writer.WriteLine($"  Valid Expressions: {valid}");
        writer.WriteLine($"  Invalid Expressions: {invalid}");
        writer.WriteLine();

        // Group by context type
        var byContext = resultList.GroupBy(r => r.TestCase?.ContextType ?? "Unknown")
            .OrderBy(g => g.Key);

        writer.WriteLine("Results by Resource Type:");
        foreach (var group in byContext)
        {
            var groupPassed = group.Count(r => r.Passed);
            var groupTotal = group.Count();
            writer.WriteLine($"  {group.Key}: {groupPassed}/{groupTotal} passed");
        }
        writer.WriteLine();

        // List failures
        var failures = resultList.Where(r => !r.Passed).ToList();
        if (failures.Any())
        {
            writer.WriteLine("Failed Tests:");
            writer.WriteLine("--------------");
            foreach (var failure in failures)
            {
                writer.WriteLine($"  [{failure.TestCase?.Key}] {failure.TestCase?.ContextPath}");
                writer.WriteLine($"    Expression: {failure.TestCase?.Expression}");
                if (failure.Errors.Any())
                {
                    writer.WriteLine($"    Errors: {string.Join("; ", failure.Errors)}");
                }
                writer.WriteLine();
            }
        }

        // Performance statistics
        var times = resultList.Select(r => r.ExecutionTimeMs).ToList();
        if (times.Any())
        {
            writer.WriteLine("Performance Statistics:");
            writer.WriteLine($"  Total Time: {times.Sum()} ms");
            writer.WriteLine($"  Average Time: {times.Average():F2} ms");
            writer.WriteLine($"  Min Time: {times.Min()} ms");
            writer.WriteLine($"  Max Time: {times.Max()} ms");
        }
    }

    /// <summary>
    /// Reads test results from a JSON file.
    /// </summary>
    /// <param name="filePath">The input file path.</param>
    /// <returns>The deserialized test results.</returns>
    public static IEnumerable<TestCaseResult> ReadFromJson(string filePath)
    {
        var json = File.ReadAllText(filePath);
        return JsonSerializer.Deserialize<List<TestCaseResult>>(json, JsonOptions) ?? new List<TestCaseResult>();
    }

    private static string EscapeCsv(string value)
    {
        if (string.IsNullOrEmpty(value))
            return "";

        if (value.Contains(',') || value.Contains('"') || value.Contains('\n') || value.Contains('\r'))
        {
            return $"\"{value.Replace("\"", "\"\"")}\"";
        }

        return value;
    }
}

/// <summary>
/// Test result aggregator for collecting results during test runs.
/// </summary>
public class TestResultAggregator
{
    private readonly List<TestCaseResult> _results = new();
    private readonly object _lock = new();

    /// <summary>
    /// Adds a test result to the aggregator.
    /// </summary>
    public void AddResult(TestCaseResult result)
    {
        lock (_lock)
        {
            _results.Add(result);
        }
    }

    /// <summary>
    /// Gets all collected results.
    /// </summary>
    public IReadOnlyList<TestCaseResult> Results
    {
        get
        {
            lock (_lock)
            {
                return _results.ToList();
            }
        }
    }

    /// <summary>
    /// Clears all collected results.
    /// </summary>
    public void Clear()
    {
        lock (_lock)
        {
            _results.Clear();
        }
    }

    /// <summary>
    /// Gets the count of passed tests.
    /// </summary>
    public int PassedCount => _results.Count(r => r.Passed);

    /// <summary>
    /// Gets the count of failed tests.
    /// </summary>
    public int FailedCount => _results.Count(r => !r.Passed);

    /// <summary>
    /// Gets the total count of tests.
    /// </summary>
    public int TotalCount => _results.Count;
}
