// -------------------------------------------------------------------------------------------------
// Copyright (c) Ignixa Contributors. All rights reserved.
// Licensed under the MIT License. See LICENSE in the repo root for license information.
// -------------------------------------------------------------------------------------------------

// Ported from Test.FhirPath.Validator\TestFileDefinition.cs
// Shared test infrastructure for defining test cases

namespace Tests.Ignixa.FhirPath.Validator.Common;

/// <summary>
/// Represents a test case definition for FhirPath expression validation.
/// </summary>
public class TestFileDefinition
{
    /// <summary>
    /// Gets or sets the FHIR context type (e.g., "Patient", "Observation").
    /// </summary>
    public string? ContextType { get; set; }

    /// <summary>
    /// Gets or sets the element path context (e.g., "Patient.name", "Observation.value").
    /// </summary>
    public string? ContextPath { get; set; }

    /// <summary>
    /// Gets or sets the FhirPath expression to validate.
    /// </summary>
    public string? Expression { get; set; }

    /// <summary>
    /// Gets or sets the invariant key or test identifier.
    /// </summary>
    public string? Key { get; set; }

    /// <summary>
    /// Gets or sets whether the expression is expected to be valid.
    /// </summary>
    public bool ExpectedValid { get; set; } = true;

    /// <summary>
    /// Gets or sets the expected return type(s) from the expression.
    /// </summary>
    public string? ExpectedReturnType { get; set; }

    /// <summary>
    /// Gets or sets a description of the test case.
    /// </summary>
    public string? Description { get; set; }

    /// <summary>
    /// Gets or sets the source of the test case (e.g., "R4B Specification", "US Core IG").
    /// </summary>
    public string? Source { get; set; }

    /// <summary>
    /// Gets or sets additional notes about the test case.
    /// </summary>
    public string? Notes { get; set; }

    /// <summary>
    /// Creates a test case definition from invariant data.
    /// </summary>
    public static TestFileDefinition FromInvariant(string contextPath, string key, string expression, bool expectedValid = true)
    {
        return new TestFileDefinition
        {
            ContextPath = contextPath,
            ContextType = contextPath.Contains('.') ? contextPath.Split('.')[0] : contextPath,
            Key = key,
            Expression = expression,
            ExpectedValid = expectedValid,
            ExpectedReturnType = "boolean"
        };
    }

    /// <summary>
    /// Creates a test case definition from search parameter data.
    /// </summary>
    public static TestFileDefinition FromSearchParameter(string resourceType, string name, string expression, string searchType, bool expectedValid = true)
    {
        return new TestFileDefinition
        {
            ContextType = resourceType,
            ContextPath = resourceType,
            Key = name,
            Expression = expression,
            ExpectedValid = expectedValid,
            Description = $"Search parameter type: {searchType}"
        };
    }

    /// <summary>
    /// Gets the root FHIR type from the context.
    /// </summary>
    public string RootType => ContextPath?.Contains('.') == true
        ? ContextPath.Split('.')[0]
        : ContextPath ?? ContextType ?? "Resource";

    /// <summary>
    /// Returns a string representation of this test case.
    /// </summary>
    public override string ToString()
    {
        return $"[{Key}] {ContextPath ?? ContextType}: {Expression}";
    }
}

/// <summary>
/// Represents the result of a test case execution.
/// </summary>
public class TestCaseResult
{
    /// <summary>
    /// Gets or sets the test case definition.
    /// </summary>
    public TestFileDefinition? TestCase { get; set; }

    /// <summary>
    /// Gets or sets whether the test passed.
    /// </summary>
    public bool Passed { get; set; }

    /// <summary>
    /// Gets or sets whether the expression was valid.
    /// </summary>
    public bool ExpressionValid { get; set; }

    /// <summary>
    /// Gets or sets the inferred types from validation.
    /// </summary>
    public List<string> InferredTypes { get; set; } = new();

    /// <summary>
    /// Gets or sets any error messages from validation.
    /// </summary>
    public List<string> Errors { get; set; } = new();

    /// <summary>
    /// Gets or sets any warning messages from validation.
    /// </summary>
    public List<string> Warnings { get; set; } = new();

    /// <summary>
    /// Gets or sets the execution time in milliseconds.
    /// </summary>
    public long ExecutionTimeMs { get; set; }

    /// <summary>
    /// Gets or sets any notes about the test result.
    /// </summary>
    public string? Notes { get; set; }
}
