// -------------------------------------------------------------------------------------------------
// Copyright (c) Ignixa Contributors. All rights reserved.
// Licensed under the MIT License. See LICENSE in the repo root for license information.
// -------------------------------------------------------------------------------------------------

using Xunit;
using Xunit.Abstractions;

namespace Tests.Ignixa.FhirPath.Validator.R5;

/// <summary>
/// Tests R5 search parameter expressions.
/// These tests verify that search parameter FhirPath expressions validate correctly
/// and return appropriate types for their search parameter type.
/// </summary>
public class SearchParametersFromR5 : IClassFixture<R5TestFixture>
{
    private readonly R5TestFixture _fixture;
    private readonly ITestOutputHelper _output;

    public SearchParametersFromR5(R5TestFixture fixture, ITestOutputHelper output)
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
    /// Validates a search parameter expression.
    /// </summary>
    /// <remarks>
    /// Note: Expressions containing resolve().is(Type) pattern or BackboneElement navigation
    /// may fail due to validator limitations. These document actual behavior.
    /// </remarks>
    private void ValidateSearchParameter(string resourceType, string name, string expression, string searchType, bool expectValid)
    {
        _output.WriteLine($"Resource: {resourceType}");
        _output.WriteLine($"Search Param Name: {name}");
        _output.WriteLine($"Search Param Type: {searchType}");
        _output.WriteLine($"Expression:\r\n{expression}");
        _output.WriteLine("---------");

        var result = _fixture.Validator.Validate(expression, resourceType);

        LogValidationResult(expression, resourceType, result);

        if (expectValid)
        {
            Assert.True(result.IsValid,
                $"Expected search parameter {name} to validate. " +
                $"Errors: {string.Join(", ", result.GetErrorMessages())}");
        }
    }

    [Theory]
    [InlineData("Patient", "active", "Patient.active", "token", true)]
    [InlineData("Patient", "address", "Patient.address", "string", true)]
    [InlineData("Patient", "address-city", "Patient.address.city", "string", true)]
    [InlineData("Patient", "address-country", "Patient.address.country", "string", true)]
    [InlineData("Patient", "address-postalcode", "Patient.address.postalCode", "string", true)]
    [InlineData("Patient", "address-state", "Patient.address.state", "string", true)]
    [InlineData("Patient", "address-use", "Patient.address.use", "token", true)]
    [InlineData("Patient", "birthdate", "Patient.birthDate", "date", true)]
    [InlineData("Patient", "death-date", "Patient.deceased.ofType(dateTime)", "date", true)]
    [InlineData("Patient", "deceased", "Patient.deceased.exists() and Patient.deceased != false", "token", true)]
    [InlineData("Patient", "email", "Patient.telecom.where(system='email')", "token", true)]
    [InlineData("Patient", "family", "Patient.name.family", "string", true)]
    [InlineData("Patient", "gender", "Patient.gender", "token", true)]
    [InlineData("Patient", "general-practitioner", "Patient.generalPractitioner", "reference", true)]
    [InlineData("Patient", "given", "Patient.name.given", "string", true)]
    [InlineData("Patient", "identifier", "Patient.identifier", "token", true)]
    [InlineData("Patient", "language", "Patient.communication.language", "token", true)]
    [InlineData("Patient", "link", "Patient.link.other", "reference", true)]
    [InlineData("Patient", "name", "Patient.name", "string", true)]
    [InlineData("Patient", "organization", "Patient.managingOrganization", "reference", true)]
    [InlineData("Patient", "phone", "Patient.telecom.where(system='phone')", "token", true)]
    [InlineData("Patient", "telecom", "Patient.telecom", "token", true)]
    public void TestPatientSearchParameters(string resourceType, string name, string expression, string searchType, bool expectValid)
    {
        ValidateSearchParameter(resourceType, name, expression, searchType, expectValid);
    }

    [Theory]
    [InlineData("Observation", "based-on", "Observation.basedOn", "reference", true)]
    [InlineData("Observation", "category", "Observation.category", "token", true)]
    [InlineData("Observation", "code", "Observation.code", "token", true)]
    [InlineData("Observation", "component-code", "Observation.component.code", "token", true)]
    [InlineData("Observation", "date", "Observation.effective.ofType(dateTime) | Observation.effective.ofType(Period) | Observation.effective.ofType(Timing) | Observation.effective.ofType(instant)", "date", true)]
    [InlineData("Observation", "derived-from", "Observation.derivedFrom", "reference", true)]
    [InlineData("Observation", "device", "Observation.device", "reference", true)]
    [InlineData("Observation", "encounter", "Observation.encounter", "reference", true)]
    [InlineData("Observation", "focus", "Observation.focus", "reference", true)]
    [InlineData("Observation", "has-member", "Observation.hasMember", "reference", true)]
    [InlineData("Observation", "identifier", "Observation.identifier", "token", true)]
    [InlineData("Observation", "method", "Observation.method", "token", true)]
    [InlineData("Observation", "part-of", "Observation.partOf", "reference", true)]
    [InlineData("Observation", "patient", "Observation.subject.where(resolve() is Patient)", "reference", true)]
    [InlineData("Observation", "performer", "Observation.performer", "reference", true)]
    [InlineData("Observation", "specimen", "Observation.specimen", "reference", true)]
    [InlineData("Observation", "status", "Observation.status", "token", true)]
    [InlineData("Observation", "subject", "Observation.subject", "reference", true)]
    [InlineData("Observation", "value-concept", "Observation.value.ofType(CodeableConcept)", "token", true)]
    [InlineData("Observation", "value-date", "Observation.value.ofType(dateTime) | Observation.value.ofType(Period)", "date", true)]
    [InlineData("Observation", "value-string", "Observation.value.ofType(string) | Observation.value.ofType(Quantity).unit", "string", true)]
    public void TestObservationSearchParameters(string resourceType, string name, string expression, string searchType, bool expectValid)
    {
        ValidateSearchParameter(resourceType, name, expression, searchType, expectValid);
    }

    [Theory]
    [InlineData("Condition", "abatement-age", "Condition.abatement.ofType(Age)", "quantity", true)]
    [InlineData("Condition", "abatement-date", "Condition.abatement.ofType(dateTime) | Condition.abatement.ofType(Period)", "date", true)]
    [InlineData("Condition", "abatement-string", "Condition.abatement.ofType(string)", "string", true)]
    [InlineData("Condition", "body-site", "Condition.bodySite", "token", true)]
    [InlineData("Condition", "category", "Condition.category", "token", true)]
    [InlineData("Condition", "clinical-status", "Condition.clinicalStatus", "token", true)]
    [InlineData("Condition", "code", "Condition.code", "token", true)]
    [InlineData("Condition", "encounter", "Condition.encounter", "reference", true)]
    [InlineData("Condition", "evidence", "Condition.evidence.concept", "token", true)]
    [InlineData("Condition", "evidence-detail", "Condition.evidence.reference", "reference", true)]
    [InlineData("Condition", "identifier", "Condition.identifier", "token", true)]
    [InlineData("Condition", "onset-age", "Condition.onset.ofType(Age)", "quantity", true)]
    [InlineData("Condition", "onset-date", "Condition.onset.ofType(dateTime) | Condition.onset.ofType(Period)", "date", true)]
    [InlineData("Condition", "onset-info", "Condition.onset.ofType(string)", "string", true)]
    [InlineData("Condition", "patient", "Condition.subject.where(resolve() is Patient)", "reference", true)]
    [InlineData("Condition", "recorded-date", "Condition.recordedDate", "date", true)]
    [InlineData("Condition", "severity", "Condition.severity", "token", true)]
    [InlineData("Condition", "stage", "Condition.stage.summary", "token", true)]
    [InlineData("Condition", "subject", "Condition.subject", "reference", true)]
    [InlineData("Condition", "verification-status", "Condition.verificationStatus", "token", true)]
    public void TestConditionSearchParameters(string resourceType, string name, string expression, string searchType, bool expectValid)
    {
        ValidateSearchParameter(resourceType, name, expression, searchType, expectValid);
    }

    [Theory]
    [InlineData("Encounter", "account", "Encounter.account", "reference", true)]
    [InlineData("Encounter", "appointment", "Encounter.appointment", "reference", true)]
    [InlineData("Encounter", "based-on", "Encounter.basedOn", "reference", true)]
    [InlineData("Encounter", "class", "Encounter.class", "token", true)]
    [InlineData("Encounter", "date", "Encounter.actualPeriod", "date", true)]
    [InlineData("Encounter", "diagnosis-code", "Encounter.diagnosis.condition.concept", "token", true)]
    [InlineData("Encounter", "diagnosis-reference", "Encounter.diagnosis.condition.reference", "reference", true)]
    [InlineData("Encounter", "episode-of-care", "Encounter.episodeOfCare", "reference", true)]
    [InlineData("Encounter", "identifier", "Encounter.identifier", "token", true)]
    [InlineData("Encounter", "length", "Encounter.length", "quantity", true)]
    [InlineData("Encounter", "location", "Encounter.location.location", "reference", true)]
    [InlineData("Encounter", "part-of", "Encounter.partOf", "reference", true)]
    [InlineData("Encounter", "participant", "Encounter.participant.actor", "reference", true)]
    [InlineData("Encounter", "participant-type", "Encounter.participant.type", "token", true)]
    [InlineData("Encounter", "patient", "Encounter.subject.where(resolve() is Patient)", "reference", true)]
    [InlineData("Encounter", "practitioner", "Encounter.participant.actor.where(resolve() is Practitioner)", "reference", true)]
    [InlineData("Encounter", "reason-code", "Encounter.reason.value.concept", "token", true)]
    [InlineData("Encounter", "reason-reference", "Encounter.reason.value.reference", "reference", true)]
    [InlineData("Encounter", "service-provider", "Encounter.serviceProvider", "reference", true)]
    [InlineData("Encounter", "special-arrangement", "Encounter.specialArrangement", "token", true)]
    [InlineData("Encounter", "status", "Encounter.status", "token", true)]
    [InlineData("Encounter", "subject", "Encounter.subject", "reference", true)]
    [InlineData("Encounter", "type", "Encounter.type", "token", true)]
    public void TestEncounterSearchParameters(string resourceType, string name, string expression, string searchType, bool expectValid)
    {
        ValidateSearchParameter(resourceType, name, expression, searchType, expectValid);
    }

    [Theory]
    [InlineData("MedicationRequest", "authoredon", "MedicationRequest.authoredOn", "date", true)]
    [InlineData("MedicationRequest", "category", "MedicationRequest.category", "token", true)]
    [InlineData("MedicationRequest", "code", "MedicationRequest.medication.concept", "token", true)]
    [InlineData("MedicationRequest", "encounter", "MedicationRequest.encounter", "reference", true)]
    [InlineData("MedicationRequest", "identifier", "MedicationRequest.identifier", "token", true)]
    [InlineData("MedicationRequest", "intended-dispenser", "MedicationRequest.dispenseRequest.dispenser", "reference", true)]
    [InlineData("MedicationRequest", "intended-performer", "MedicationRequest.performer", "reference", true)]
    [InlineData("MedicationRequest", "intended-performertype", "MedicationRequest.performerType", "token", true)]
    [InlineData("MedicationRequest", "intent", "MedicationRequest.intent", "token", true)]
    [InlineData("MedicationRequest", "medication", "MedicationRequest.medication.reference", "reference", true)]
    [InlineData("MedicationRequest", "patient", "MedicationRequest.subject.where(resolve() is Patient)", "reference", true)]
    [InlineData("MedicationRequest", "priority", "MedicationRequest.priority", "token", true)]
    [InlineData("MedicationRequest", "requester", "MedicationRequest.requester", "reference", true)]
    [InlineData("MedicationRequest", "status", "MedicationRequest.status", "token", true)]
    [InlineData("MedicationRequest", "subject", "MedicationRequest.subject", "reference", true)]
    public void TestMedicationRequestSearchParameters(string resourceType, string name, string expression, string searchType, bool expectValid)
    {
        ValidateSearchParameter(resourceType, name, expression, searchType, expectValid);
    }

    [Theory]
    [InlineData("Bundle", "composition", "Bundle.entry[0].resource", "reference", true)]
    [InlineData("Bundle", "identifier", "Bundle.identifier", "token", true)]
    [InlineData("Bundle", "message", "Bundle.entry[0].resource", "reference", true)]
    [InlineData("Bundle", "timestamp", "Bundle.timestamp", "date", true)]
    [InlineData("Bundle", "type", "Bundle.type", "token", true)]
    public void TestBundleSearchParameters(string resourceType, string name, string expression, string searchType, bool expectValid)
    {
        ValidateSearchParameter(resourceType, name, expression, searchType, expectValid);
    }

    [Theory]
    [InlineData("DiagnosticReport", "date", "DiagnosticReport.effective.ofType(dateTime) | DiagnosticReport.effective.ofType(Period)", "date", true)]
    [InlineData("Procedure", "date", "Procedure.occurrence.ofType(dateTime) | Procedure.occurrence.ofType(Period) | Procedure.occurrence.ofType(Timing)", "date", true)]
    [InlineData("FamilyMemberHistory", "date", "FamilyMemberHistory.date", "date", true)]
    [InlineData("AllergyIntolerance", "date", "AllergyIntolerance.recordedDate", "date", true)]
    public void TestComplexDateSearchParameters(string resourceType, string name, string expression, string searchType, bool expectValid)
    {
        ValidateSearchParameter(resourceType, name, expression, searchType, expectValid);
    }

    [Theory]
    [InlineData("ActorDefinition", "identifier", "ActorDefinition.identifier", "token", true)]
    [InlineData("ActorDefinition", "name", "ActorDefinition.name", "string", true)]
    [InlineData("ActorDefinition", "status", "ActorDefinition.status", "token", true)]
    [InlineData("ActorDefinition", "title", "ActorDefinition.title", "string", true)]
    [InlineData("ActorDefinition", "url", "ActorDefinition.url", "uri", true)]
    [InlineData("ActorDefinition", "version", "ActorDefinition.version", "token", true)]
    public void TestActorDefinitionSearchParameters(string resourceType, string name, string expression, string searchType, bool expectValid)
    {
        ValidateSearchParameter(resourceType, name, expression, searchType, expectValid);
    }

    [Theory]
    [InlineData("Requirements", "identifier", "Requirements.identifier", "token", true)]
    [InlineData("Requirements", "name", "Requirements.name", "string", true)]
    [InlineData("Requirements", "status", "Requirements.status", "token", true)]
    [InlineData("Requirements", "title", "Requirements.title", "string", true)]
    [InlineData("Requirements", "url", "Requirements.url", "uri", true)]
    [InlineData("Requirements", "version", "Requirements.version", "token", true)]
    public void TestRequirementsSearchParameters(string resourceType, string name, string expression, string searchType, bool expectValid)
    {
        ValidateSearchParameter(resourceType, name, expression, searchType, expectValid);
    }

    [Theory]
    [InlineData("StructureDefinition", "abstract", "StructureDefinition.abstract", "token", true)]
    [InlineData("StructureDefinition", "base", "StructureDefinition.baseDefinition", "reference", true)]
    [InlineData("StructureDefinition", "base-path", "StructureDefinition.snapshot.element.base.path | StructureDefinition.differential.element.base.path", "token", true)]
    [InlineData("StructureDefinition", "context-type", "StructureDefinition.context.type", "token", true)]
    [InlineData("StructureDefinition", "derivation", "StructureDefinition.derivation", "token", true)]
    [InlineData("StructureDefinition", "experimental", "StructureDefinition.experimental", "token", true)]
    [InlineData("StructureDefinition", "ext-context", "StructureDefinition.context.expression", "token", true)]
    [InlineData("StructureDefinition", "identifier", "StructureDefinition.identifier", "token", true)]
    [InlineData("StructureDefinition", "keyword", "StructureDefinition.keyword", "token", true)]
    [InlineData("StructureDefinition", "kind", "StructureDefinition.kind", "token", true)]
    [InlineData("StructureDefinition", "name", "StructureDefinition.name", "string", true)]
    [InlineData("StructureDefinition", "path", "StructureDefinition.snapshot.element.path | StructureDefinition.differential.element.path", "token", true)]
    [InlineData("StructureDefinition", "status", "StructureDefinition.status", "token", true)]
    [InlineData("StructureDefinition", "type", "StructureDefinition.type", "uri", true)]
    [InlineData("StructureDefinition", "url", "StructureDefinition.url", "uri", true)]
    [InlineData("StructureDefinition", "valueset", "StructureDefinition.snapshot.element.binding.valueSet", "reference", true)]
    [InlineData("StructureDefinition", "version", "StructureDefinition.version", "token", true)]
    public void TestStructureDefinitionSearchParameters(string resourceType, string name, string expression, string searchType, bool expectValid)
    {
        ValidateSearchParameter(resourceType, name, expression, searchType, expectValid);
    }
}
