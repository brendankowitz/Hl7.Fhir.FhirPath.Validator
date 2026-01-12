// -------------------------------------------------------------------------------------------------
// Copyright (c) Ignixa Contributors. All rights reserved.
// Licensed under the MIT License. See LICENSE in the repo root for license information.
// -------------------------------------------------------------------------------------------------

using Ignixa.FhirPath.Analysis;
using Ignixa.FhirPath.Visitors;

namespace Ignixa.FhirPath.Validator;

/// <summary>
/// Represents the result of validating a FhirPath expression.
/// </summary>
/// <remarks>
/// This class wraps the <see cref="AnalysisResult"/> from the FhirPath analyzer
/// and provides convenient access to validation outcomes, inferred types, and issues.
/// </remarks>
public sealed class ValidationResult
{
    private readonly AnalysisResult _analysisResult;

    /// <summary>
    /// Initializes a new instance of the <see cref="ValidationResult"/> class.
    /// </summary>
    /// <param name="analysisResult">The analysis result from the FhirPath analyzer.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="analysisResult"/> is null.</exception>
    public ValidationResult(AnalysisResult analysisResult)
    {
        ArgumentNullException.ThrowIfNull(analysisResult);
        _analysisResult = analysisResult;
    }

    /// <summary>
    /// Gets a value indicating whether the FhirPath expression is valid.
    /// </summary>
    /// <value>
    /// True if the expression is valid (no errors); otherwise, false.
    /// </value>
    public bool IsValid => _analysisResult.IsValid;

    /// <summary>
    /// Gets a value indicating whether the result contains warnings.
    /// </summary>
    /// <value>
    /// True if there are warnings; otherwise, false.
    /// </value>
    public bool HasWarnings => _analysisResult.HasWarnings;

    /// <summary>
    /// Gets the inferred type names from the expression evaluation.
    /// </summary>
    /// <value>
    /// A collection of FHIR type names that the expression could return.
    /// </value>
    /// <example>
    /// For "Patient.name", this might return ["HumanName"].
    /// For "Patient.deceased", this might return ["boolean", "dateTime"].
    /// </example>
    public IEnumerable<string> TypeNames => _analysisResult.TypeNames;

    /// <summary>
    /// Gets the inferred types from the expression evaluation as a FhirPathTypeSet.
    /// </summary>
    /// <value>
    /// The FhirPathTypeSet representing the possible types the expression could return.
    /// </value>
    public Ignixa.FhirPath.Visitors.FhirPathTypeSet InferredTypes => _analysisResult.InferredTypes;

    /// <summary>
    /// Gets the underlying analysis result from the FhirPath analyzer.
    /// </summary>
    /// <value>
    /// The AnalysisResult that this ValidationResult wraps.
    /// </value>
    public AnalysisResult AnalysisResult => _analysisResult;

    /// <summary>
    /// Gets all validation issues (errors and warnings).
    /// </summary>
    /// <value>
    /// A collection of all validation issues found during analysis.
    /// </value>
    public IReadOnlyCollection<ValidationIssue> Issues => _analysisResult.Issues;

    /// <summary>
    /// Gets all error issues.
    /// </summary>
    /// <returns>
    /// A collection of validation issues with Error severity.
    /// </returns>
    public IEnumerable<ValidationIssue> GetErrors()
    {
        return _analysisResult.Issues.Where(i => i.Severity == ValidationIssueSeverity.Error);
    }

    /// <summary>
    /// Gets all warning issues.
    /// </summary>
    /// <returns>
    /// A collection of validation issues with Warning severity.
    /// </returns>
    public IEnumerable<ValidationIssue> GetWarnings()
    {
        return _analysisResult.Issues.Where(i => i.Severity == ValidationIssueSeverity.Warning);
    }

    /// <summary>
    /// Gets all error messages.
    /// </summary>
    /// <returns>
    /// A collection of error message strings.
    /// </returns>
    public IEnumerable<string> GetErrorMessages()
    {
        return GetErrors().Select(e => e.Message);
    }

    /// <summary>
    /// Gets all warning messages.
    /// </summary>
    /// <returns>
    /// A collection of warning message strings.
    /// </returns>
    public IEnumerable<string> GetWarningMessages()
    {
        return GetWarnings().Select(w => w.Message);
    }

    /// <summary>
    /// Returns a string representation of the validation result.
    /// </summary>
    /// <returns>
    /// A string containing the validation status and any issues.
    /// </returns>
    public override string ToString()
    {
        if (IsValid && !HasWarnings)
        {
            return $"Valid. Types: {string.Join(", ", TypeNames)}";
        }

        var parts = new List<string>();

        if (!IsValid)
        {
            parts.Add($"Invalid ({GetErrors().Count()} error(s))");
        }
        else
        {
            parts.Add("Valid");
        }

        if (HasWarnings)
        {
            parts.Add($"{GetWarnings().Count()} warning(s)");
        }

        return string.Join(". ", parts);
    }
}
