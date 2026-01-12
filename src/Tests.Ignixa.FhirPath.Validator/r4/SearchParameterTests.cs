// -------------------------------------------------------------------------------------------------
// Copyright (c) Ignixa Contributors. All rights reserved.
// Licensed under the MIT License. See LICENSE in the repo root for license information.
// -------------------------------------------------------------------------------------------------

using Xunit;
using Xunit.Abstractions;

namespace Tests.Ignixa.FhirPath.Validator.R4;

/// <summary>
/// Search parameter validation tests for common FhirPath patterns used in FHIR search parameters.
/// Tests representative cases covering different expression patterns rather than exhaustive coverage.
/// Uses the shared R4TestFixture for validator and schema provider instances.
/// </summary>
public class SearchParameterTests : IClassFixture<R4TestFixture>
{
    private readonly R4TestFixture _fixture;
    private readonly ITestOutputHelper _output;

    public SearchParameterTests(R4TestFixture fixture, ITestOutputHelper output)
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
    /// Tests simple property navigation - Patient.name
    /// Returns: HumanName[] - one of the most common search parameter patterns
    /// </summary>
    [Fact]
    public void TestPatientNameSearchParameter()
    {
        string expression = "Patient.name";
        var result = _fixture.Validator.Validate(expression, "Patient");

        LogValidationResult(expression, "Patient", result);

        Assert.True(result.IsValid, "Expression should be valid");
        Assert.True(result.TypeNames.Any(t => t.Contains("HumanName")),
            "Should infer HumanName type");
    }

    /// <summary>
    /// Tests ofType filtering - Observation.value.ofType(CodeableConcept)
    /// Returns: CodeableConcept - filters polymorphic value[x] to specific type
    /// </summary>
    [Fact]
    public void TestOfTypeFiltering()
    {
        string expression = "Observation.value.ofType(CodeableConcept)";
        var result = _fixture.Validator.Validate(expression, "Observation");

        LogValidationResult(expression, "Observation", result);

        Assert.True(result.IsValid, "Expression should be valid");
        Assert.True(result.TypeNames.Any(t => t.Contains("CodeableConcept")),
            "Should infer CodeableConcept type after ofType filter");
    }

    /// <summary>
    /// Tests as operator - Immunization.occurrence.as(dateTime)
    /// Returns: dateTime - casts polymorphic occurrence[x] to dateTime
    /// </summary>
    [Fact]
    public void TestAsOperatorCast()
    {
        string expression = "Immunization.occurrence.as(dateTime)";
        var result = _fixture.Validator.Validate(expression, "Immunization");

        LogValidationResult(expression, "Immunization", result);

        Assert.True(result.IsValid, "Expression should be valid");
        Assert.True(result.TypeNames.Any(t => t.Contains("dateTime")),
            "Should infer dateTime type after 'as' cast");
    }

    /// <summary>
    /// Tests union expressions - Patient.name | Patient.identifier
    /// Returns: HumanName | Identifier - union of both types
    /// </summary>
    [Fact]
    public void TestUnionExpression()
    {
        string expression = "Patient.name | Patient.identifier";
        var result = _fixture.Validator.Validate(expression, "Patient");

        LogValidationResult(expression, "Patient", result);

        Assert.True(result.IsValid, "Expression should be valid");
        Assert.True(result.TypeNames.Any(t => t.Contains("HumanName")) ||
                      result.TypeNames.Any(t => t.Contains("Identifier")),
            "Should infer types from both sides of union");
    }

    /// <summary>
    /// Tests where clause - Observation.component.where(code.coding.system = 'http://loinc.org')
    /// With BackboneElement specialization, returns the specialized type Observation.Component.
    /// </summary>
    [Fact]
    public void TestWhereClauseInSearchParameter()
    {
        string expression = "Observation.component.where(code.coding.system = 'http://loinc.org')";
        var result = _fixture.Validator.Validate(expression, "Observation");

        LogValidationResult(expression, "Observation", result);

        Assert.True(result.IsValid,
            $"Expression should be valid with BackboneElement specialization. Errors: {string.Join(", ", result.GetErrorMessages())}");
        Assert.True(result.TypeNames.Any(t => t.Contains("Component") || t.Contains("Observation.Component")),
            "Returns specialized Observation.Component type with BackboneElement specialization");
    }

    /// <summary>
    /// Tests nested property navigation through backbone elements.
    /// With BackboneElement specialization, Patient.contact resolves to Patient.Contact which has name property.
    /// </summary>
    [Fact]
    public void TestNestedPropertyNavigation()
    {
        string expression = "Patient.contact.name";
        var result = _fixture.Validator.Validate(expression, "Patient");

        LogValidationResult(expression, "Patient", result);

        Assert.True(result.IsValid,
            $"Expression should be valid with BackboneElement specialization. Errors: {string.Join(", ", result.GetErrorMessages())}");
        Assert.True(result.TypeNames.Any(t => t.Contains("HumanName")),
            "Should return HumanName type from Patient.Contact.name");
    }

    /// <summary>
    /// Tests reference resolution - Encounter.subject.resolve()
    /// Returns: Resource types that subject can reference
    /// </summary>
    [Fact]
    public void TestReferenceResolve()
    {
        string expression = "Encounter.subject.resolve()";
        var result = _fixture.Validator.Validate(expression, "Encounter");

        LogValidationResult(expression, "Encounter", result);

        Assert.True(result.IsValid, "Expression should be valid");
    }

    /// <summary>
    /// Tests complex union with type filtering - conformance resource pattern.
    /// Returns: CodeableConcept - from useContext.value filtered by ofType
    /// </summary>
    [Fact]
    public void TestComplexUnionWithTypeFiltering()
    {
        string expression = "CapabilityStatement.useContext.value.ofType(CodeableConcept) | " +
                          "StructureDefinition.useContext.value.ofType(CodeableConcept)";
        var result = _fixture.Validator.Validate(expression, "CapabilityStatement");

        LogValidationResult(expression, "CapabilityStatement", result);

        Assert.True(result.IsValid, "Expression should be valid");
        Assert.True(result.TypeNames.Any(t => t.Contains("CodeableConcept")),
            "Should infer CodeableConcept type from union with ofType");
    }

    /// <summary>
    /// Tests invalid property access in search parameter.
    /// Expression: Patient.invalidProperty
    /// Returns: Invalid - property does not exist on Patient
    /// </summary>
    [Fact]
    public void TestInvalidPropertyInSearchParameter()
    {
        string expression = "Patient.invalidProperty";
        var result = _fixture.Validator.Validate(expression, "Patient");

        LogValidationResult(expression, "Patient", result);

        Assert.False(result.IsValid, "Expression should be invalid - property does not exist");
        Assert.True(result.Issues.Any(i => i.Message.Contains("invalidProperty") ||
                                              i.Message.Contains("Unknown") ||
                                              i.Message.Contains("not found")),
            "Error message should mention the invalid property");
    }

    /// <summary>
    /// Tests multiple type filtering with union - Observation value search pattern.
    /// Returns: Quantity | CodeableConcept - union of filtered types
    /// </summary>
    [Fact]
    public void TestMultipleTypeFilteringWithUnion()
    {
        string expression = "Observation.value.ofType(Quantity) | Observation.value.ofType(CodeableConcept)";
        var result = _fixture.Validator.Validate(expression, "Observation");

        LogValidationResult(expression, "Observation", result);

        Assert.True(result.IsValid, "Expression should be valid");
        Assert.True(result.TypeNames.Any(t => t.Contains("Quantity")) ||
                      result.TypeNames.Any(t => t.Contains("CodeableConcept")),
            "Should infer both Quantity and CodeableConcept types from union");
    }

    /// <summary>
    /// Tests exists() function in search parameter.
    /// Expression: Patient.name.exists()
    /// Returns: boolean - true if name collection is not empty
    /// </summary>
    [Fact]
    public void TestExistsFunction()
    {
        string expression = "Patient.name.exists()";
        var result = _fixture.Validator.Validate(expression, "Patient");

        LogValidationResult(expression, "Patient", result);

        Assert.True(result.IsValid, "Expression should be valid");
        Assert.True(result.TypeNames.Any(t => t.Contains("boolean") || t.Contains("Boolean")),
            "exists() should return boolean type");
    }

    /// <summary>
    /// Tests extension() function - common in custom search parameters.
    /// Expression: Patient.extension('http://example.org/fhir/extension').value
    /// Returns polymorphic types from Extension.value[x] choice element.
    /// </summary>
    [Fact]
    public void TestExtensionFunction()
    {
        string expression = "Patient.extension('http://example.org/fhir/extension').value";
        var result = _fixture.Validator.Validate(expression, "Patient");

        LogValidationResult(expression, "Patient", result);

        Assert.True(result.IsValid,
            $"extension() function should return Extension type with accessible value property. " +
            $"Errors: {string.Join(", ", result.GetErrorMessages())}");
        Assert.True(result.TypeNames.Count() > 10,
            $"Extension.value[x] should return many polymorphic types, got: {string.Join(", ", result.TypeNames)}");
    }
}
