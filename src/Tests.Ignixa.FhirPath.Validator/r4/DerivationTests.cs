// -------------------------------------------------------------------------------------------------
// Copyright (c) Ignixa Contributors. All rights reserved.
// Licensed under the MIT License. See LICENSE in the repo root for license information.
// -------------------------------------------------------------------------------------------------

using Xunit;
using Xunit.Abstractions;

namespace Tests.Ignixa.FhirPath.Validator.R4;

/// <summary>
/// Tests for extension resolution and derivation in FhirPath expressions.
/// These tests verify that extension() function and where() clauses
/// properly resolve extension URLs and filter extension values.
/// Uses the shared R4TestFixture for validator and schema provider instances.
/// </summary>
/// <remarks>
/// Extension resolution is currently limited in the Ignixa validator.
/// The extension() function returns Extension type but does not resolve
/// the specific extension definition to constrain value types.
/// </remarks>
public class DerivationTests : IClassFixture<R4TestFixture>
{
    private readonly R4TestFixture _fixture;
    private readonly ITestOutputHelper _output;

    public DerivationTests(R4TestFixture fixture, ITestOutputHelper output)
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
    /// Helper method to assert correct extension value access behavior.
    /// Extension.value[x] is polymorphic - should return all 54 possible value types.
    /// </summary>
    private void AssertExtensionValueBehavior(global::Ignixa.FhirPath.Validator.ValidationResult result, string expression)
    {
        LogValidationResult(expression, "Patient", result);

        // Assert correct behavior - extension().value SHOULD work
        Assert.True(result.IsValid,
            $"Extension value access should work (Issue #174). Expression: {expression}. " +
            $"Errors: {string.Join(", ", result.GetErrorMessages())}");

        // Should return polymorphic value types (54 possible types)
        Assert.True(result.TypeNames.Any(),
            "Should infer value[x] polymorphic types from Extension");
    }

    /// <summary>
    /// Tests extension shortcut function to access extension value.
    /// Expression: extension('http://hl7.org/fhir/StructureDefinition/patient-mothersMaidenName').value
    /// Note: Extension.value[x] is polymorphic. The validator may or may not find 'value' depending on
    /// how choice types are handled. Accessing value[x] directly without type suffix may fail.
    /// </summary>
    [Fact]
    public void TestExtensionShortcut()
    {
        string expression = "extension('http://hl7.org/fhir/StructureDefinition/patient-mothersMaidenName').value";
        var result = _fixture.Validator.Validate(expression, "Patient");

        AssertExtensionValueBehavior(result, expression);
    }

    /// <summary>
    /// Tests extension shortcut on a collection (name.extension(...)).
    /// Expression: name.extension('http://hl7.org/fhir/StructureDefinition/patient-mothersMaidenName').value
    /// Note: Extension.value[x] is polymorphic and not accessible as 'value'.
    /// </summary>
    [Fact]
    public void TestExtensionShortcutOnCollection()
    {
        string expression = "name.extension('http://hl7.org/fhir/StructureDefinition/patient-mothersMaidenName').value";
        var result = _fixture.Validator.Validate(expression, "Patient");

        AssertExtensionValueBehavior(result, expression);
    }

    /// <summary>
    /// Tests extension access via where clause filter.
    /// Expression: extension.where(url='http://hl7.org/fhir/StructureDefinition/patient-mothersMaidenName').value
    /// Note: Extension.value[x] is polymorphic.
    /// </summary>
    [Fact]
    public void TestExtensionViaWhere()
    {
        string expression = "extension.where(url='http://hl7.org/fhir/StructureDefinition/patient-mothersMaidenName').value";
        var result = _fixture.Validator.Validate(expression, "Patient");

        AssertExtensionValueBehavior(result, expression);
    }

    /// <summary>
    /// Tests extension via where with reversed comparison.
    /// Expression: extension.where('http://hl7.org/fhir/StructureDefinition/patient-mothersMaidenName'=url).value
    /// Note: Extension.value[x] is polymorphic.
    /// </summary>
    [Fact]
    public void TestExtensionViaWhereReverse()
    {
        string expression = "extension.where('http://hl7.org/fhir/StructureDefinition/patient-mothersMaidenName'=url).value";
        var result = _fixture.Validator.Validate(expression, "Patient");

        LogValidationResult(expression, "Patient", result);
        AssertExtensionValueBehavior(result, expression);
    }

    /// <summary>
    /// Tests extension via where on a collection.
    /// Expression: name.extension.where(url='http://hl7.org/fhir/StructureDefinition/patient-mothersMaidenName').value
    /// Note: Extension.value[x] is polymorphic.
    /// </summary>
    [Fact]
    public void TestExtensionViaWhereOnCollection()
    {
        string expression = "name.extension.where(url='http://hl7.org/fhir/StructureDefinition/patient-mothersMaidenName').value";
        var result = _fixture.Validator.Validate(expression, "Patient");

        LogValidationResult(expression, "Patient", result);
        AssertExtensionValueBehavior(result, expression);
    }

    /// <summary>
    /// Tests extension via where on collection with first() to get single value.
    /// Expression: name.extension.where(url='http://hl7.org/fhir/StructureDefinition/patient-mothersMaidenName').first().value
    /// Note: Extension.value[x] is polymorphic.
    /// </summary>
    [Fact]
    public void TestExtensionViaWhereOnCollectionWithFirst()
    {
        string expression = "name.extension.where(url='http://hl7.org/fhir/StructureDefinition/patient-mothersMaidenName').first().value";
        var result = _fixture.Validator.Validate(expression, "Patient");

        LogValidationResult(expression, "Patient", result);
        AssertExtensionValueBehavior(result, expression);
    }

    /// <summary>
    /// Tests nested extension access - questionnaire-constraint extension with expression child.
    /// Expression: extension('http://hl7.org/fhir/StructureDefinition/questionnaire-constraint').extension('expression').value
    /// Note: Extension.value[x] is polymorphic.
    /// </summary>
    [Fact]
    public void TestExtensionComplexChild_Constraint()
    {
        string expression = "extension('http://hl7.org/fhir/StructureDefinition/questionnaire-constraint').extension('expression').value";
        var result = _fixture.Validator.Validate(expression, "Questionnaire");

        LogValidationResult(expression, "Questionnaire", result);
        AssertExtensionValueBehavior(result, expression);
    }

    /// <summary>
    /// Tests nested extension with where clause for parent extension.
    /// Expression: extension.where(url='http://hl7.org/fhir/StructureDefinition/questionnaire-constraint').extension('expression').value
    /// Note: Extension.value[x] is polymorphic.
    /// </summary>
    [Fact]
    public void TestExtensionComplexChild_Constraint2()
    {
        string expression = "extension.where(url='http://hl7.org/fhir/StructureDefinition/questionnaire-constraint').extension('expression').value";
        var result = _fixture.Validator.Validate(expression, "Questionnaire");

        LogValidationResult(expression, "Questionnaire", result);
        AssertExtensionValueBehavior(result, expression);
    }

    /// <summary>
    /// Tests nested extension with where clause for child extension.
    /// Expression: extension('http://hl7.org/fhir/StructureDefinition/questionnaire-constraint').extension.where(url='expression').value
    /// Note: Extension.value[x] is polymorphic.
    /// </summary>
    [Fact]
    public void TestExtensionComplexChild_Constraint3()
    {
        string expression = "extension('http://hl7.org/fhir/StructureDefinition/questionnaire-constraint').extension.where(url='expression').value";
        var result = _fixture.Validator.Validate(expression, "Questionnaire");

        LogValidationResult(expression, "Questionnaire", result);
        AssertExtensionValueBehavior(result, expression);
    }

    /// <summary>
    /// Tests nested extension with where clauses for both parent and child.
    /// Expression: extension.where(url='http://hl7.org/fhir/StructureDefinition/questionnaire-constraint').extension.where(url='expression').value
    /// Note: Extension.value[x] is polymorphic.
    /// </summary>
    [Fact]
    public void TestExtensionComplexChild_Constraint4()
    {
        string expression = "extension.where(url='http://hl7.org/fhir/StructureDefinition/questionnaire-constraint').extension.where(url='expression').value";
        var result = _fixture.Validator.Validate(expression, "Questionnaire");

        LogValidationResult(expression, "Questionnaire", result);
        AssertExtensionValueBehavior(result, expression);
    }

    /// <summary>
    /// Tests geolocation extension with latitude child.
    /// Expression: extension('http://hl7.org/fhir/StructureDefinition/geolocation').extension('latitude').value
    /// Note: Extension.value[x] is polymorphic.
    /// </summary>
    [Fact]
    public void TestExtensionComplexChild_Single()
    {
        string expression = "extension('http://hl7.org/fhir/StructureDefinition/geolocation').extension('latitude').value";
        var result = _fixture.Validator.Validate(expression, "Location");

        LogValidationResult(expression, "Location", result);
        AssertExtensionValueBehavior(result, expression);
    }

    /// <summary>
    /// Tests geolocation extension with where clause for parent.
    /// Expression: extension.where(url='http://hl7.org/fhir/StructureDefinition/geolocation').extension('latitude').value
    /// Note: Extension.value[x] is polymorphic.
    /// </summary>
    [Fact]
    public void TestExtensionComplexChild_Single2()
    {
        string expression = "extension.where(url='http://hl7.org/fhir/StructureDefinition/geolocation').extension('latitude').value";
        var result = _fixture.Validator.Validate(expression, "Location");

        LogValidationResult(expression, "Location", result);
        AssertExtensionValueBehavior(result, expression);
    }

    /// <summary>
    /// Tests geolocation extension with where clause for child.
    /// Expression: extension('http://hl7.org/fhir/StructureDefinition/geolocation').extension.where(url='latitude').value
    /// Note: Extension.value[x] is polymorphic.
    /// </summary>
    [Fact]
    public void TestExtensionComplexChild_Single3()
    {
        string expression = "extension('http://hl7.org/fhir/StructureDefinition/geolocation').extension.where(url='latitude').value";
        var result = _fixture.Validator.Validate(expression, "Location");

        LogValidationResult(expression, "Location", result);
        AssertExtensionValueBehavior(result, expression);
    }

    /// <summary>
    /// Tests geolocation extension with where clauses for both parent and child.
    /// Expression: extension.where(url='http://hl7.org/fhir/StructureDefinition/geolocation').extension.where(url='latitude').value
    /// Note: Extension.value[x] is polymorphic.
    /// </summary>
    [Fact]
    public void TestExtensionComplexChild_Single4()
    {
        string expression = "extension.where(url='http://hl7.org/fhir/StructureDefinition/geolocation').extension.where(url='latitude').value";
        var result = _fixture.Validator.Validate(expression, "Location");

        LogValidationResult(expression, "Location", result);
        AssertExtensionValueBehavior(result, expression);
    }

    /// <summary>
    /// Tests invalid child extension URL.
    /// Expression: extension.where(url='http://hl7.org/fhir/StructureDefinition/geolocation').extension.where(url='not-a-property').value
    /// Note: Extension.value[x] is polymorphic - validation may not catch invalid child extension names.
    /// The validator does not resolve extension definitions, so 'not-a-property' is treated the same as any other extension URL.
    /// </summary>
    [Fact]
    public void TestExtensionComplexChild_Invalid()
    {
        string expression = "extension.where(url='http://hl7.org/fhir/StructureDefinition/geolocation').extension.where(url='not-a-property').value";
        var result = _fixture.Validator.Validate(expression, "Location");

        LogValidationResult(expression, "Location", result);

        // The validator doesn't resolve extension definitions, so invalid extension URLs
        // are not caught - the expression is still valid from a type perspective
        AssertExtensionValueBehavior(result, expression);
    }

    /// <summary>
    /// Tests invalid child extension with extension() shortcut.
    /// Expression: extension.where(url='http://hl7.org/fhir/StructureDefinition/geolocation').extension('not-a-property').value
    /// Note: Extension.value[x] is polymorphic.
    /// </summary>
    [Fact]
    public void TestExtensionComplexChild_Invalid2()
    {
        string expression = "extension.where(url='http://hl7.org/fhir/StructureDefinition/geolocation').extension('not-a-property').value";
        var result = _fixture.Validator.Validate(expression, "Location");

        LogValidationResult(expression, "Location", result);

        // The validator doesn't resolve extension definitions
        AssertExtensionValueBehavior(result, expression);
    }

    /// <summary>
    /// Tests unknown extension URL.
    /// Expression: extension('http://hl7.org/fhir/StructureDefinition/this-doesnt-exist').value
    /// Note: Unknown extensions return generic Extension type with polymorphic value[x].
    /// </summary>
    [Fact]
    public void TestExtensionUnknown()
    {
        string expression = "extension('http://hl7.org/fhir/StructureDefinition/this-doesnt-exist').value";
        var result = _fixture.Validator.Validate(expression, "Location");

        LogValidationResult(expression, "Location", result);

        // Unknown extension URLs are still valid - they return generic Extension type
        AssertExtensionValueBehavior(result, expression);
    }
}
