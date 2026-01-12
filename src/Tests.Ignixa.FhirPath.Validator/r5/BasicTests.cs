// -------------------------------------------------------------------------------------------------
// Copyright (c) Ignixa Contributors. All rights reserved.
// Licensed under the MIT License. See LICENSE in the repo root for license information.
// -------------------------------------------------------------------------------------------------

using Xunit;
using Xunit.Abstractions;

namespace Tests.Ignixa.FhirPath.Validator.R5;

/// <summary>
/// Basic validation tests for FhirPath expressions using R5 schema.
/// Ported from the original Hl7.Fhir.FhirPath.Validator R5 test suite.
/// Uses the shared R5TestFixture for validator and schema provider instances.
/// </summary>
public class BasicTests : IClassFixture<R5TestFixture>
{
    private readonly R5TestFixture _fixture;
    private readonly ITestOutputHelper _output;

    public BasicTests(R5TestFixture fixture, ITestOutputHelper output)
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
    /// Tests where clause with telecom filter.
    /// Expression: contact.telecom.where(use='phone').system
    /// With BackboneElement specialization, contact resolves to Patient.Contact which has telecom property.
    /// </summary>
    [Fact]
    public void TestMethodWhere()
    {
        string expression = "contact.telecom.where(use='phone').system";
        var result = _fixture.Validator.Validate(expression, "Patient");

        LogValidationResult(expression, "Patient", result);

        Assert.True(result.IsValid,
            $"Expression should be valid with BackboneElement specialization. Errors: {string.Join(", ", result.GetErrorMessages())}");
        Assert.Contains(result.TypeNames, t => t.Contains("code"));
    }

    /// <summary>
    /// Tests invalid property access.
    /// Expression with invalid 'chicken' property
    /// Returns: Invalid - property does not exist
    /// </summary>
    [Fact]
    public void TestMethodInvalidProperty()
    {
        string expression = "meta.extension[0].value.line[0] | deceased | contact.name[2].select(family & '' & given.join(' ') & chicken) | name.given.first()";
        var result = _fixture.Validator.Validate(expression, "Patient");

        LogValidationResult(expression, "Patient", result);

        Assert.False(result.IsValid, "Expression should fail due to invalid properties");
    }

    /// <summary>
    /// Tests invalid function name.
    /// Expression: contact.name[2].garbageFunc(...)
    /// Returns: Invalid - garbageFunc is not a recognized function
    /// </summary>
    [Fact]
    public void TestMethodInvalidFunction()
    {
        string expression = "contact.name[2].garbageFunc(family & '' & given.join(' ') & chicken) | name.given.first()";
        var result = _fixture.Validator.Validate(expression, "Patient");

        LogValidationResult(expression, "Patient", result);

        Assert.False(result.IsValid, "Expression should fail - garbageFunc is not a valid function");
    }

    /// <summary>
    /// Tests as function for type casting using binary operator syntax.
    /// Expression: (deceased as boolean)
    /// </summary>
    [Fact]
    public void TestAsFunction()
    {
        string expression = "(deceased as boolean)";
        var result = _fixture.Validator.Validate(expression, "Patient");

        LogValidationResult(expression, "Patient", result);

        // Assert correct behavior per FHIRPath spec
        Assert.True(result.IsValid,
            $"as operator is standard FHIRPath and should be supported (Issue #169). " +
            $"Errors: {string.Join(", ", result.GetErrorMessages())}");
        Assert.True(result.TypeNames.Any(t => t.Contains("boolean", StringComparison.OrdinalIgnoreCase)),
            "as should cast to boolean type");
    }

    /// <summary>
    /// Tests as operator on choice type.
    /// Expression: Condition.abatement.as(Age)
    /// Returns: Age - filters choice type to Age
    /// </summary>
    [Fact]
    public void TestAsOperator()
    {
        string expression = "Condition.abatement.as(Age)";
        var result = _fixture.Validator.Validate(expression, "Condition");

        LogValidationResult(expression, "Condition", result);

        Assert.True(result.IsValid, "Expression should be valid");
        Assert.True(result.TypeNames.Any(t => t.Contains("Age")),
            "Should return Age type");
    }

    /// <summary>
    /// Tests union of multiple as casts using binary operator syntax.
    /// Expression: (value as Quantity) | (value as SampledData)
    /// </summary>
    [Fact]
    public void TestAsOperatorMultiple()
    {
        string expression = "(value as Quantity) | (value as SampledData)";
        var result = _fixture.Validator.Validate(expression, "Observation");

        LogValidationResult(expression, "Observation", result);

        // Assert correct behavior
        Assert.True(result.IsValid,
            $"as operator with union should be valid (Issue #169). " +
            $"Errors: {string.Join(", ", result.GetErrorMessages())}");
        Assert.True(result.TypeNames.Any(t => t.Contains("Quantity") || t.Contains("SampledData")),
            "Should return union of Quantity and SampledData types");
    }

    /// <summary>
    /// Tests union of multiple type casts using the function syntax .as(Type).
    /// Expression: value.as(Quantity) | value.as(SampledData)
    /// This is the recommended syntax that works correctly.
    /// </summary>
    [Fact]
    public void TestAsOperatorMultiple_FunctionSyntax()
    {
        string expression = "value.as(Quantity) | value.as(SampledData)";
        var result = _fixture.Validator.Validate(expression, "Observation");

        LogValidationResult(expression, "Observation", result);

        Assert.True(result.IsValid, "Function syntax .as(Type) should work correctly");
        Assert.True(result.TypeNames.Any(t =>
            t.Contains("Quantity", StringComparison.OrdinalIgnoreCase) ||
            t.Contains("SampledData", StringComparison.OrdinalIgnoreCase)),
            "Should infer Quantity or SampledData types from the union");
    }

    /// <summary>
    /// Tests select with $this and string concatenation.
    /// Expression: contact.name[2].select(family & '' & $this.given.join(' ')).substring(0,10)
    /// With BackboneElement specialization, contact resolves to Patient.Contact which has name property.
    /// </summary>
    [Fact]
    public void TestMethodSelect()
    {
        string expression = "contact.name[2].select(family & '' & $this.given.join(' ')).substring(0,10)";
        var result = _fixture.Validator.Validate(expression, "Patient");

        LogValidationResult(expression, "Patient", result);

        Assert.True(result.IsValid,
            $"Expression should be valid with BackboneElement specialization. Errors: {string.Join(", ", result.GetErrorMessages())}");
        Assert.Contains(result.TypeNames, t => t.Contains("string"));
    }

    /// <summary>
    /// Tests complex nested item navigation on Questionnaire.
    /// Note: Complex nested backbone element navigation - contact.name fails.
    /// </summary>
    [Fact]
    public void TestMethod2()
    {
        string expression = "contact.name[2] | item.item.select(item[0].item.where(linkId='i45')).text";
        var result = _fixture.Validator.Validate(expression, "Questionnaire");

        LogValidationResult(expression, "Questionnaire", result);

        // Expression involves BackboneElement navigation which has limitations
        Assert.False(result.IsValid,
            "Expression fails due to BackboneElement property access limitations");
    }

    /// <summary>
    /// Tests $this variable in select.
    /// Expression: name.select($this)
    /// Returns: string - $this references the current context (name is string on Questionnaire)
    /// </summary>
    [Fact]
    public void TestMethodThis()
    {
        string expression = "name.select($this)";
        var result = _fixture.Validator.Validate(expression, "Questionnaire");

        LogValidationResult(expression, "Questionnaire", result);

        Assert.True(result.IsValid, "Expression should be valid");
    }

    /// <summary>
    /// Tests function arguments with count result.
    /// Expression: name.given.substring(name.count())
    /// Returns: string - using count() result as substring start index
    /// </summary>
    [Fact]
    public void TestMethodArguments()
    {
        string expression = "name.given.substring(name.count())";
        var result = _fixture.Validator.Validate(expression, "Patient");

        LogValidationResult(expression, "Patient", result);

        Assert.True(result.IsValid, "Expression should be valid");
    }

    /// <summary>
    /// Tests length() function context in substring arguments.
    /// Expression: Patient.name.family.first().substring(2, length()-5)
    /// Documents actual validator behavior.
    /// </summary>
    [Fact]
    public void TestMethodArgumentsInvalid()
    {
        string expression = "Patient.name.family.first().substring(2, length()-5)";
        var result = _fixture.Validator.Validate(expression, "Patient");

        LogValidationResult(expression, "Patient", result);

        // The validator should validate this successfully - length() should resolve correctly
        Assert.True(result.IsValid,
            $"Expression should be valid - length() resolves in argument context. Errors: {string.Join(", ", result.GetErrorMessages())}");
        Assert.True(result.TypeNames.Any(t =>
            t.Contains("string", StringComparison.OrdinalIgnoreCase)),
            "Should return string type");
    }

    /// <summary>
    /// Tests valid arguments with select for proper context.
    /// Expression: Patient.name.family.first().select(substring(2, length()-5))
    /// Returns: string - proper single-value context for length()
    /// </summary>
    [Fact]
    public void TestMethodArgumentsValid2()
    {
        string expression = "Patient.name.family.first().select(substring(2, length()-5))";
        var result = _fixture.Validator.Validate(expression, "Patient");

        LogValidationResult(expression, "Patient", result);

        Assert.True(result.IsValid, "Expression should be valid");
    }

    /// <summary>
    /// Tests chained functions.
    /// Expression: name.skip(1).first().convertsToString().select($this)
    /// Returns: boolean - convertsToString returns boolean
    /// </summary>
    [Fact]
    public void TestMethod3()
    {
        string expression = "name.skip(1).first().convertsToString().select($this)";
        var result = _fixture.Validator.Validate(expression, "Patient");

        LogValidationResult(expression, "Patient", result);

        Assert.True(result.IsValid, "Expression should be valid");
    }

    /// <summary>
    /// Tests CapabilityStatement invariant.
    /// Expression: (software.empty() and implementation.empty()) or kind != 'requirements'
    /// Returns: boolean - standard invariant pattern
    /// </summary>
    [Fact]
    public void TestMethodAge()
    {
        string expression = "(software.empty() and implementation.empty()) or kind != 'requirements'";
        var result = _fixture.Validator.Validate(expression, "CapabilityStatement");

        LogValidationResult(expression, "CapabilityStatement", result);

        Assert.True(result.IsValid, "Expression should be valid");
    }

    /// <summary>
    /// Tests R5 ActorDefinition resource.
    /// Expression: name.exists() and status.exists()
    /// Returns: boolean - verifies R5-specific resource is recognized
    /// </summary>
    [Fact]
    public void TestR5ActorDefinition()
    {
        string expression = "name.exists() and status.exists()";
        var result = _fixture.Validator.Validate(expression, "ActorDefinition");

        LogValidationResult(expression, "ActorDefinition", result);

        Assert.True(result.IsValid, "Expression should be valid");
    }

    /// <summary>
    /// Tests R5 Requirements resource.
    /// Expression: statement.exists() or derivedFrom.exists()
    /// Returns: boolean - verifies R5-specific resource is recognized
    /// </summary>
    [Fact]
    public void TestR5Requirements()
    {
        string expression = "statement.exists() or derivedFrom.exists()";
        var result = _fixture.Validator.Validate(expression, "Requirements");

        LogValidationResult(expression, "Requirements", result);

        Assert.True(result.IsValid, "Expression should be valid");
    }

    /// <summary>
    /// Tests R5 TestPlan resource.
    /// Expression: testCase.exists() or scope.exists()
    /// Note: TestPlan structure has testCase and scope properties in R5.
    /// </summary>
    [Fact]
    public void TestR5TestPlan()
    {
        string expression = "testCase.exists() or scope.exists()";
        var result = _fixture.Validator.Validate(expression, "TestPlan");

        LogValidationResult(expression, "TestPlan", result);

        // Assert what SHOULD happen
        Assert.True(result.IsValid,
            $"Expression should be valid for R5 TestPlan. " +
            $"Errors: {string.Join(", ", result.GetErrorMessages())}");
        Assert.True(result.TypeNames.Any(t =>
            t.Contains("boolean", StringComparison.OrdinalIgnoreCase)),
            "exists() should return boolean");
    }

    /// <summary>
    /// Tests R5 defineVariable function.
    /// Expression: defineVariable('myVar', name.first())
    /// Note: defineVariable is an STU FhirPath function that stores a value in a variable.
    /// The parser currently does not support the .%varName syntax for variable access after definition.
    /// Testing basic defineVariable function recognition.
    /// </summary>
    [Fact]
    public void TestR5DefineVariable()
    {
        // defineVariable stores a value in a variable and returns the original focus
        // Testing basic function recognition - variable access syntax .%var is not supported
        string expression = "defineVariable('myVar', name.first())";
        var result = _fixture.Validator.Validate(expression, "Patient");

        LogValidationResult(expression, "Patient", result);

        // Assert what SHOULD happen - defineVariable should be recognized and return the focus type
        Assert.True(result.IsValid,
            $"defineVariable is an STU FhirPath function and should work. " +
            $"Errors: {string.Join(", ", result.GetErrorMessages())}");
        Assert.True(result.TypeNames.Any(t => t.Contains("Patient")),
            "defineVariable should return the focus type (Patient)");
    }
}
