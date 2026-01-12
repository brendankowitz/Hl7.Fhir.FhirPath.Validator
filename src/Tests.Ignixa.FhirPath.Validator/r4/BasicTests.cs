// -------------------------------------------------------------------------------------------------
// Copyright (c) Ignixa Contributors. All rights reserved.
// Licensed under the MIT License. See LICENSE in the repo root for license information.
// -------------------------------------------------------------------------------------------------

using Xunit;
using Xunit.Abstractions;

namespace Tests.Ignixa.FhirPath.Validator.R4;

/// <summary>
/// Basic validation tests for FhirPath expressions using the Ignixa validator.
/// Uses the shared R4TestFixture for validator and schema provider instances.
/// </summary>
public class BasicTests : IClassFixture<R4TestFixture>
{
    private readonly R4TestFixture _fixture;
    private readonly ITestOutputHelper _output;

    public BasicTests(R4TestFixture fixture, ITestOutputHelper output)
    {
        _fixture = fixture;
        _output = output;
    }

    private void LogValidationResult(string expression, string rootType, global::Ignixa.FhirPath.Validator.ValidationResult result)
    {
        _output.WriteLine($"Expression: {expression}");
        _output.WriteLine($"Root Type: {rootType}");
        _output.WriteLine($"Valid: {result.IsValid}");
        _output.WriteLine($"Inferred Types: {string.Join(", ", result.TypeNames)}");

        if (!result.IsValid || result.HasWarnings)
        {
            foreach (var issue in result.Issues)
            {
                _output.WriteLine($"  {issue.Severity}: {issue.Message}");
            }
        }

        _output.WriteLine(string.Empty);
    }

    /// <summary>
    /// Tests validation of aggregate function with sum.
    /// Expression: name.given.aggregate($total + $this, '')
    /// Returns: string - aggregate concatenates given names
    /// </summary>
    [Fact]
    public void TestMethodAggregateSum()
    {
        string expression = "name.given.aggregate($total + $this, '')";
        var result = _fixture.Validator.Validate(expression, "Patient");

        LogValidationResult(expression, "Patient", result);

        Assert.True(result.IsValid, "Expression should be valid");
        Assert.True(result.TypeNames.Contains("string") || result.TypeNames.Contains("String"),
            "aggregate should return string type");
    }

    /// <summary>
    /// Tests where clause with boolean expression.
    /// Expression: name.where(use = 'official')
    /// Returns: HumanName[] - filtered collection preserving type
    /// </summary>
    [Fact]
    public void TestWhereClause()
    {
        string expression = "name.where(use = 'official')";
        var result = _fixture.Validator.Validate(expression, "Patient");

        LogValidationResult(expression, "Patient", result);

        Assert.True(result.IsValid, "Expression should be valid");
        Assert.True(result.TypeNames.Contains("HumanName") || result.TypeNames.Any(t => t.Contains("HumanName")),
            "where clause should preserve HumanName type");
    }

    /// <summary>
    /// Tests select projection.
    /// Expression: name.select(family)
    /// Returns: string[] - projects to family property
    /// </summary>
    [Fact]
    public void TestSelectProjection()
    {
        string expression = "name.select(family)";
        var result = _fixture.Validator.Validate(expression, "Patient");

        LogValidationResult(expression, "Patient", result);

        Assert.True(result.IsValid, "Expression should be valid");
        Assert.True(result.TypeNames.Contains("string") || result.TypeNames.Contains("String"),
            "select(family) should return string type");
    }

    /// <summary>
    /// Tests basic property navigation on Patient resource.
    /// Expression: name.family
    /// Returns: string[] - family is a valid property of HumanName
    /// </summary>
    [Fact]
    public void TestBasicPropertyNavigation()
    {
        string expression = "name.family";
        var result = _fixture.Validator.Validate(expression, "Patient");

        LogValidationResult(expression, "Patient", result);

        Assert.True(result.IsValid, "Expression should be valid");
        Assert.True(result.TypeNames.Contains("string") || result.TypeNames.Contains("String"),
            "family should return string type");
    }

    /// <summary>
    /// Tests invalid property access.
    /// Expression: name.invalidProperty
    /// Returns: Invalid - invalidProperty does not exist on HumanName
    /// </summary>
    [Fact]
    public void TestInvalidPropertyAccess()
    {
        string expression = "name.invalidProperty";
        var result = _fixture.Validator.Validate(expression, "Patient");

        LogValidationResult(expression, "Patient", result);

        Assert.False(result.IsValid, "Expression should be invalid - property does not exist");
    }

    /// <summary>
    /// Tests ValidationResult helper methods.
    /// Verifies that GetErrors, GetWarnings, and ToString work correctly.
    /// </summary>
    [Fact]
    public void TestValidationResultHelpers()
    {
        string expression = "name.invalidProperty";
        var result = _fixture.Validator.Validate(expression, "Patient");

        Assert.False(result.IsValid, "Expression should be invalid");

        var errors = result.GetErrors().ToList();
        Assert.True(errors.Count > 0, "Should have at least one error");

        var errorMessages = result.GetErrorMessages().ToList();
        Assert.True(errorMessages.Count > 0, "Should have at least one error message");

        var resultString = result.ToString();
        Assert.NotNull(resultString);
        Assert.Contains("Invalid", resultString);
    }

    /// <summary>
    /// Tests that a valid expression produces a proper ValidationResult.
    /// </summary>
    [Fact]
    public void TestValidExpressionResult()
    {
        string expression = "name.family";
        var result = _fixture.Validator.Validate(expression, "Patient");

        Assert.True(result.IsValid, "Expression should be valid");
        Assert.False(result.HasWarnings, "Should not have warnings");
        Assert.Equal(0, result.GetErrors().Count());

        var resultString = result.ToString();
        Assert.NotNull(resultString);
        Assert.Contains("Valid", resultString);

        Assert.NotNull(result.AnalysisResult);
        Assert.NotNull(result.InferredTypes);
    }
}
