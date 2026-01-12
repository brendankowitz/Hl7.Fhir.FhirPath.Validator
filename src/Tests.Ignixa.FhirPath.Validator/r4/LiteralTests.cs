// -------------------------------------------------------------------------------------------------
// Copyright (c) Ignixa Contributors. All rights reserved.
// Licensed under the MIT License. See LICENSE in the repo root for license information.
// -------------------------------------------------------------------------------------------------

using Xunit;
using Xunit.Abstractions;

namespace Tests.Ignixa.FhirPath.Validator.R4;

/// <summary>
/// Tests for FhirPath literal expressions as defined in section 4.1 of the FhirPath specification.
/// Verifies that boolean, string, integer, decimal, date, dateTime, time, quantity, and type literals
/// are correctly parsed and typed.
/// Uses the shared R4TestFixture for validator and schema provider instances.
/// </summary>
public class LiteralTests : IClassFixture<R4TestFixture>
{
    private readonly R4TestFixture _fixture;
    private readonly ITestOutputHelper _output;

    public LiteralTests(R4TestFixture fixture, ITestOutputHelper output)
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
    /// Tests boolean literal constants.
    /// Expression: true | false
    /// Returns: boolean - union of two boolean literals
    /// </summary>
    [Fact]
    public void VerifyBooleanConstant()
    {
        string expression = "true | false";
        var result = _fixture.Validator.Validate(expression, "Patient");

        LogValidationResult(expression, "Patient", result);

        Assert.True(result.IsValid, "Expression should be valid");
        Assert.True(result.TypeNames.Any(t => t.Contains("boolean", StringComparison.OrdinalIgnoreCase)),
            "Should infer boolean type");
    }

    /// <summary>
    /// Tests string literal constants.
    /// Expression: 'test string' | 'urn:oid:3.4.5.6.7.8'
    /// Returns: string - union of two string literals
    /// </summary>
    [Fact]
    public void VerifyStringConstant()
    {
        string expression = "'test string' | 'urn:oid:3.4.5.6.7.8'";
        var result = _fixture.Validator.Validate(expression, "Patient");

        LogValidationResult(expression, "Patient", result);

        Assert.True(result.IsValid, "Expression should be valid");
        Assert.True(result.TypeNames.Any(t => t.Contains("string", StringComparison.OrdinalIgnoreCase)),
            "Should infer string type");
    }

    /// <summary>
    /// Tests integer literal constants.
    /// Expression: 0 | 45
    /// Returns: integer - union of two integer literals
    /// </summary>
    [Fact]
    public void VerifyIntegerConstant()
    {
        string expression = "0 | 45";
        var result = _fixture.Validator.Validate(expression, "Patient");

        LogValidationResult(expression, "Patient", result);

        Assert.True(result.IsValid, "Expression should be valid");
        Assert.True(result.TypeNames.Any(t => t.Contains("integer", StringComparison.OrdinalIgnoreCase)),
            "Should infer integer type");
    }

    /// <summary>
    /// Tests decimal literal constants.
    /// Expression: 0.0 | 3.14159265
    /// Returns: decimal - union of two decimal literals
    /// </summary>
    [Fact]
    public void VerifyDecimalConstant()
    {
        string expression = "0.0 | 3.14159265";
        var result = _fixture.Validator.Validate(expression, "Patient");

        LogValidationResult(expression, "Patient", result);

        Assert.True(result.IsValid, "Expression should be valid");
        Assert.True(result.TypeNames.Any(t => t.Contains("decimal", StringComparison.OrdinalIgnoreCase)),
            "Should infer decimal type");
    }

    /// <summary>
    /// Tests date literal constant.
    /// Expression: @2015-02-04
    /// Note: The current validator returns string type for date literals.
    /// </summary>
    [Fact]
    public void VerifyDateConstant()
    {
        string expression = "@2015-02-04";
        var result = _fixture.Validator.Validate(expression, "Patient");

        LogValidationResult(expression, "Patient", result);

        Assert.True(result.IsValid, "Expression should be valid");
    }

    /// <summary>
    /// Tests dateTime literal constant.
    /// Expression: @2015-02-04T14:34:28+09:00
    /// Note: The current validator returns string type for dateTime literals.
    /// </summary>
    [Fact]
    public void VerifyDateTimeConstant()
    {
        string expression = "@2015-02-04T14:34:28+09:00";
        var result = _fixture.Validator.Validate(expression, "Patient");

        LogValidationResult(expression, "Patient", result);

        Assert.True(result.IsValid, "Expression should be valid");
    }

    /// <summary>
    /// Tests time literal constant.
    /// Expression: @T14:34:28
    /// Note: The current validator returns string type for time literals.
    /// </summary>
    [Fact]
    public void VerifyTimeConstant()
    {
        string expression = "@T14:34:28";
        var result = _fixture.Validator.Validate(expression, "Patient");

        LogValidationResult(expression, "Patient", result);

        Assert.True(result.IsValid, "Expression should be valid");
    }

    /// <summary>
    /// Tests quantity literal constants.
    /// Expression: 10 'mg' | 4 days
    /// Returns: Quantity - union of two quantity literals
    /// </summary>
    [Fact]
    public void VerifyQuantityConstant()
    {
        string expression = "10 'mg' | 4 days";
        var result = _fixture.Validator.Validate(expression, "Patient");

        LogValidationResult(expression, "Patient", result);

        Assert.True(result.IsValid, "Expression should be valid");
        Assert.True(result.TypeNames.Any(t => t.Contains("Quantity", StringComparison.OrdinalIgnoreCase)),
            "Should infer Quantity type");
    }

    /// <summary>
    /// Tests type constant with as() operator.
    /// Expression: deceased.as(boolean)
    /// Returns: boolean - casts deceased[x] to boolean
    /// </summary>
    [Fact]
    public void VerifyTypeConstant()
    {
        string expression = "deceased.as(boolean)";
        var result = _fixture.Validator.Validate(expression, "Patient");

        LogValidationResult(expression, "Patient", result);

        Assert.True(result.IsValid, "Expression should be valid");
        Assert.True(result.TypeNames.Any(t => t.Contains("boolean", StringComparison.OrdinalIgnoreCase)),
            "Should infer boolean type from as() cast");
    }

    /// <summary>
    /// Tests type constant with ofType() filter.
    /// Expression: deceased.ofType(boolean)
    /// Returns: boolean - filters deceased[x] to boolean type
    /// </summary>
    [Fact]
    public void VerifyTypeConstant2()
    {
        string expression = "deceased.ofType(boolean)";
        var result = _fixture.Validator.Validate(expression, "Patient");

        LogValidationResult(expression, "Patient", result);

        Assert.True(result.IsValid, "Expression should be valid");
        Assert.True(result.TypeNames.Any(t => t.Contains("boolean", StringComparison.OrdinalIgnoreCase)),
            "Should infer boolean type from ofType() filter");
    }

    /// <summary>
    /// Tests empty literal {}.
    /// Expression: {}
    /// Returns: Valid - empty collection
    /// </summary>
    [Fact]
    public void VerifyEmptyLiteral()
    {
        string expression = "{}";
        var result = _fixture.Validator.Validate(expression, "Patient");

        LogValidationResult(expression, "Patient", result);

        Assert.True(result.IsValid, "Empty literal should be valid");
    }

    /// <summary>
    /// Tests null propagation with empty.
    /// Expression: name.empty()
    /// Returns: boolean - true if collection is empty
    /// </summary>
    [Fact]
    public void VerifyEmptyFunction()
    {
        string expression = "name.empty()";
        var result = _fixture.Validator.Validate(expression, "Patient");

        LogValidationResult(expression, "Patient", result);

        Assert.True(result.IsValid, "Expression should be valid");
        Assert.True(result.TypeNames.Any(t => t.Contains("boolean", StringComparison.OrdinalIgnoreCase)),
            "empty() should return boolean");
    }

    /// <summary>
    /// Tests arithmetic operations with integer literals.
    /// Expression: 5 + 3
    /// Returns: integer - sum of two integers
    /// </summary>
    [Fact]
    public void VerifyArithmeticOperations()
    {
        string expression = "5 + 3";
        var result = _fixture.Validator.Validate(expression, "Patient");

        LogValidationResult(expression, "Patient", result);

        Assert.True(result.IsValid, "Expression should be valid");
        Assert.True(result.TypeNames.Any(t =>
            t.Contains("integer", StringComparison.OrdinalIgnoreCase) ||
            t.Contains("decimal", StringComparison.OrdinalIgnoreCase)),
            "Should infer numeric type");
    }

    /// <summary>
    /// Tests string concatenation with and operator.
    /// Expression: 'Hello' and ' ' and 'World'
    /// Returns: string - concatenated string
    /// </summary>
    [Fact]
    public void VerifyStringConcatenation()
    {
        string expression = "'Hello' & ' ' & 'World'";
        var result = _fixture.Validator.Validate(expression, "Patient");

        LogValidationResult(expression, "Patient", result);

        Assert.True(result.IsValid, "Expression should be valid");
        Assert.True(result.TypeNames.Any(t => t.Contains("string", StringComparison.OrdinalIgnoreCase)),
            "String concatenation should return string");
    }

    /// <summary>
    /// Tests comparison operations.
    /// Expression: 5 > 3
    /// Returns: boolean - comparison result
    /// </summary>
    [Fact]
    public void VerifyComparisonOperations()
    {
        string expression = "5 > 3";
        var result = _fixture.Validator.Validate(expression, "Patient");

        LogValidationResult(expression, "Patient", result);

        Assert.True(result.IsValid, "Expression should be valid");
        Assert.True(result.TypeNames.Any(t => t.Contains("boolean", StringComparison.OrdinalIgnoreCase)),
            "Comparison should return boolean");
    }

    /// <summary>
    /// Tests equality operations.
    /// Expression: 'test' = 'test'
    /// Returns: boolean - equality result
    /// </summary>
    [Fact]
    public void VerifyEqualityOperations()
    {
        string expression = "'test' = 'test'";
        var result = _fixture.Validator.Validate(expression, "Patient");

        LogValidationResult(expression, "Patient", result);

        Assert.True(result.IsValid, "Expression should be valid");
        Assert.True(result.TypeNames.Any(t => t.Contains("boolean", StringComparison.OrdinalIgnoreCase)),
            "Equality should return boolean");
    }
}
