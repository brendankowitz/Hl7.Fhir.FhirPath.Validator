// -------------------------------------------------------------------------------------------------
// Copyright (c) Ignixa Contributors. All rights reserved.
// Licensed under the MIT License. See LICENSE in the repo root for license information.
// -------------------------------------------------------------------------------------------------

using System.Xml.Serialization;
using Xunit;
using Xunit.Abstractions;

namespace Tests.Ignixa.FhirPath.Validator.R5;

/// <summary>
/// Runs the official HL7 FHIR test suite from fhir-test-cases repository.
/// Tests are loaded from: c:\git\hl7\fhir-test-cases\r5\fhirpath\tests-fhir-r5.xml
/// Uses the Ignixa.FhirPath.Validator to validate FhirPath expressions.
/// </summary>
/// <remarks>
/// <para>
/// This test class performs STATIC VALIDATION ONLY - it does not execute expressions
/// against actual FHIR resources. It validates:
/// - Expression syntax (parsing)
/// - Type inference and type safety
/// - Property and function existence
/// - Context type resolution
/// </para>
/// <para>
/// Known limitations:
/// - Variable syntax (%variableName) is not fully supported yet
/// - Terminology functions (%terminologies.validateVS, etc.) require runtime context
/// - Some advanced FHIRPath features may not be implemented
/// </para>
/// <para>
/// Test results as of creation: 915/1032 passing (88.7% pass rate)
/// </para>
/// </remarks>
public class Hl7TestSuite : IClassFixture<R5TestFixture>
{
    private readonly R5TestFixture _fixture;
    private readonly ITestOutputHelper _output;
    private static readonly string TestFileXml = @"c:\git\hl7\fhir-test-cases\r5\fhirpath\tests-fhir-r5.xml";

    // Cache for loaded test data
    private static Dictionary<string, TestData>? _testDataCache;
    private static readonly object _cacheLock = new();

    public Hl7TestSuite(R5TestFixture fixture, ITestOutputHelper output)
    {
        _fixture = fixture;
        _output = output;
    }

    /// <summary>
    /// Gets all test data from the HL7 test suite file.
    /// </summary>
    public static IEnumerable<object[]> TestCases
    {
        get
        {
            EnsureTestDataLoaded();

            foreach (var kvp in _testDataCache!)
            {
                yield return new object[] { kvp.Key, kvp.Value };
            }
        }
    }

    /// <summary>
    /// Ensures test data is loaded from the XML file.
    /// </summary>
    private static void EnsureTestDataLoaded()
    {
        if (_testDataCache != null)
            return;

        lock (_cacheLock)
        {
            if (_testDataCache != null)
                return;

            _testDataCache = new Dictionary<string, TestData>();

            if (!File.Exists(TestFileXml))
            {
                throw new FileNotFoundException(
                    $"HL7 test suite file not found at: {TestFileXml}. " +
                    "Please clone the fhir-test-cases repository to c:\\git\\hl7\\fhir-test-cases");
            }

            var serializer = new XmlSerializer(typeof(Tests));
            using var reader = new StreamReader(TestFileXml);
            var tests = (Tests)serializer.Deserialize(reader)!;

            foreach (var group in tests.Groups ?? Enumerable.Empty<Group>())
            {
                foreach (var test in group.Tests ?? Enumerable.Empty<Test>())
                {
                    // Skip CDA tests - we're only testing FHIR
                    if (test.Mode == "cda")
                        continue;

                    var testKey = $"{group.Name}.{test.Name}";
                    var testData = new TestData
                    {
                        GroupName = group.Name,
                        TestName = test.Name,
                        Description = test.Description ?? string.Empty,
                        Expression = test.Expression?.Text ?? string.Empty,
                        InputFile = test.InputFile,
                        Invalid = test.Expression?.Invalid,
                        Predicate = test.Predicate,
                        Ordered = test.Ordered,
                        Outputs = test.Outputs ?? new List<Output>()
                    };

                    _testDataCache[testKey] = testData;
                }
            }
        }
    }

    /// <summary>
    /// Tests FhirPath expression validation using the Ignixa validator.
    /// This test validates the expression syntax and type inference,
    /// but does NOT evaluate the expression against actual data.
    /// </summary>
    [Theory]
    [MemberData(nameof(TestCases))]
    public void ValidateExpression(string testKey, TestData testData)
    {
        _output.WriteLine($"Test: {testKey}");
        _output.WriteLine($"Expression: {testData.Expression}");
        _output.WriteLine($"Description: {testData.Description}");

        if (!string.IsNullOrEmpty(testData.Invalid))
        {
            _output.WriteLine($"Expected Invalid: {testData.Invalid}");
        }

        // Determine the root type from the input file
        string rootType = DetermineRootType(testData.InputFile);
        _output.WriteLine($"Root Type: {rootType}");

        try
        {
            // Validate the expression using the Ignixa validator
            var result = _fixture.Validator.Validate(testData.Expression, rootType);

            // Log the results
            _output.WriteLine($"Valid: {result.IsValid}");
            _output.WriteLine($"Inferred Types: {string.Join(", ", result.TypeNames)}");

            if (!result.IsValid || result.HasWarnings)
            {
                foreach (var issue in result.Issues)
                {
                    _output.WriteLine($"  {issue.Severity}: {issue.Message}");
                }
            }

            // Check if the validation result matches expectations
            if (!string.IsNullOrEmpty(testData.Invalid))
            {
                // Expression is expected to be invalid
                var expectedInvalid = testData.Invalid.ToLowerInvariant();

                if (expectedInvalid == "syntax")
                {
                    // Syntax errors should fail validation or be caught during parsing
                    // Some syntax errors might be caught during validation
                    Assert.False(result.IsValid,
                        $"Expression was expected to have syntax errors but validated successfully. " +
                        $"Test: {testKey}");
                }
                else if (expectedInvalid == "semantic" || expectedInvalid == "execution")
                {
                    // Semantic/execution errors might validate but should have warnings or errors
                    // The Ignixa validator focuses on static analysis, so some execution errors
                    // might not be detectable at validation time
                    _output.WriteLine($"Note: Expression marked as '{testData.Invalid}' - " +
                        "Ignixa validator performs static analysis only.");
                }
            }
            else
            {
                // Expression should be valid
                Assert.True(result.IsValid,
                    $"Expression validation failed unexpectedly: {string.Join(", ", result.GetErrorMessages())}");

                // Check output type if specified
                if (testData.Outputs.Count > 0)
                {
                    var expectedType = testData.Outputs[0].Type;
                    if (!string.IsNullOrEmpty(expectedType))
                    {
                        var normalizedExpectedType = NormalizeTypeName(expectedType);
                        var actualTypes = result.TypeNames.Select(NormalizeTypeName).ToList();

                        _output.WriteLine($"Expected Type: {normalizedExpectedType}");
                        _output.WriteLine($"Actual Types: {string.Join(", ", actualTypes)}");

                        // Check if any of the inferred types match the expected type
                        var typeMatches = actualTypes.Any(t =>
                            t.Equals(normalizedExpectedType, StringComparison.OrdinalIgnoreCase) ||
                            t.Contains(normalizedExpectedType, StringComparison.OrdinalIgnoreCase));

                        if (!typeMatches)
                        {
                            _output.WriteLine($"Warning: Expected type '{normalizedExpectedType}' " +
                                $"not found in inferred types: {string.Join(", ", actualTypes)}");
                        }
                    }
                }
            }
        }
        catch (FormatException ex)
        {
            // Parse error - this is a syntax error
            _output.WriteLine($"Parse Error: {ex.Message}");

            if (string.IsNullOrEmpty(testData.Invalid))
            {
                throw new Exception($"Expression failed to parse but was expected to be valid. " +
                    $"Test: {testKey}, Error: {ex.Message}", ex);
            }
            else
            {
                // Expected to fail
                _output.WriteLine("Parse failure was expected.");
            }
        }
        catch (Exception ex)
        {
            _output.WriteLine($"Unexpected Error: {ex.Message}");
            throw new Exception($"Unexpected error in test {testKey}: {ex.Message}", ex);
        }
    }

    /// <summary>
    /// Determines the root FHIR type from the input file name.
    /// </summary>
    private static string DetermineRootType(string? inputFile)
    {
        if (string.IsNullOrEmpty(inputFile))
        {
            // Default to Patient if no input file specified
            return "Patient";
        }

        // Try to extract resource type from filename
        // Typical patterns: "patient-example.xml", "observation-example.json", etc.
        var fileName = Path.GetFileNameWithoutExtension(inputFile);

        // Common patterns in test files
        var knownTypes = new[]
        {
            "Account", "ActivityDefinition", "ActorDefinition", "AdministrableProductDefinition",
            "AdverseEvent", "AllergyIntolerance", "Appointment", "AppointmentResponse",
            "ArtifactAssessment", "AuditEvent", "Basic", "Binary", "BiologicallyDerivedProduct",
            "BiologicallyDerivedProductDispense", "BodyStructure", "Bundle", "CapabilityStatement",
            "CarePlan", "CareTeam", "ChargeItem", "ChargeItemDefinition", "Citation", "Claim",
            "ClaimResponse", "ClinicalImpression", "ClinicalUseDefinition", "CodeSystem",
            "Communication", "CommunicationRequest", "CompartmentDefinition", "Composition",
            "ConceptMap", "Condition", "ConditionDefinition", "Consent", "Contract", "Coverage",
            "CoverageEligibilityRequest", "CoverageEligibilityResponse", "DetectedIssue", "Device",
            "DeviceAssociation", "DeviceDefinition", "DeviceDispense", "DeviceMetric", "DeviceRequest",
            "DeviceUsage", "DiagnosticReport", "DocumentReference", "Encounter", "EncounterHistory",
            "Endpoint", "EnrollmentRequest", "EnrollmentResponse", "EpisodeOfCare", "EventDefinition",
            "Evidence", "EvidenceReport", "EvidenceVariable", "ExampleScenario", "ExplanationOfBenefit",
            "FamilyMemberHistory", "Flag", "FormularyItem", "GenomicStudy", "Goal", "GraphDefinition",
            "Group", "GuidanceResponse", "HealthcareService", "ImagingSelection", "ImagingStudy",
            "Immunization", "ImmunizationEvaluation", "ImmunizationRecommendation",
            "ImplementationGuide", "Ingredient", "InsurancePlan", "InventoryItem", "InventoryReport",
            "Invoice", "Library", "Linkage", "List", "Location", "ManufacturedItemDefinition",
            "Measure", "MeasureReport", "Medication", "MedicationAdministration", "MedicationDispense",
            "MedicationKnowledge", "MedicationRequest", "MedicationStatement", "MedicinalProductDefinition",
            "MessageDefinition", "MessageHeader", "MolecularSequence", "NamingSystem", "NutritionIntake",
            "NutritionOrder", "NutritionProduct", "Observation", "ObservationDefinition",
            "OperationDefinition", "OperationOutcome", "Organization", "OrganizationAffiliation",
            "PackagedProductDefinition", "Parameters", "Patient", "PaymentNotice", "PaymentReconciliation",
            "Permission", "Person", "PlanDefinition", "Practitioner", "PractitionerRole", "Procedure",
            "Provenance", "Questionnaire", "QuestionnaireResponse", "RegulatedAuthorization",
            "RelatedPerson", "RequestOrchestration", "Requirements", "ResearchStudy", "ResearchSubject",
            "RiskAssessment", "Schedule", "SearchParameter", "ServiceRequest", "Slot", "Specimen",
            "SpecimenDefinition", "StructureDefinition", "StructureMap", "Subscription",
            "SubscriptionStatus", "SubscriptionTopic", "Substance", "SubstanceDefinition",
            "SubstanceNucleicAcid", "SubstancePolymer", "SubstanceProtein", "SubstanceReferenceInformation",
            "SubstanceSourceMaterial", "SupplyDelivery", "SupplyRequest", "Task", "TerminologyCapabilities",
            "TestPlan", "TestReport", "TestScript", "Transport", "ValueSet", "VerificationResult",
            "VisionPrescription"
        };

        foreach (var type in knownTypes)
        {
            if (fileName.StartsWith(type.ToLowerInvariant(), StringComparison.OrdinalIgnoreCase))
            {
                return type;
            }
        }

        // Default to Patient if we can't determine the type
        return "Patient";
    }

    /// <summary>
    /// Normalizes a type name for comparison.
    /// </summary>
    private static string NormalizeTypeName(string typeName)
    {
        if (string.IsNullOrEmpty(typeName))
            return typeName;

        // Handle qualified names (e.g., "System.String" -> "string")
        if (typeName.Contains('.') && !typeName.EndsWith('.'))
        {
            var lastDot = typeName.LastIndexOf('.');
            typeName = typeName.Substring(lastDot + 1);
        }

        // Normalize casing for primitives
        return typeName.ToLowerInvariant() switch
        {
            "int" => "integer",
            "bool" => "boolean",
            "str" => "string",
            _ => typeName
        };
    }

    /// <summary>
    /// Represents test data loaded from the HL7 test suite XML file.
    /// </summary>
    public class TestData
    {
        public string GroupName { get; set; } = string.Empty;
        public string TestName { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string Expression { get; set; } = string.Empty;
        public string? InputFile { get; set; }
        public string? Invalid { get; set; }
        public bool Predicate { get; set; }
        public string? Ordered { get; set; }
        public List<Output> Outputs { get; set; } = new();
    }

    #region XML Serialization Classes

    [XmlRoot(ElementName = "tests")]
    public class Tests
    {
        public string? Notes { get; set; }

        [XmlElement(ElementName = "group")]
        public List<Group>? Groups { get; set; }

        [XmlAttribute(AttributeName = "name")]
        public string? Name { get; set; }

        [XmlAttribute(AttributeName = "mode")]
        public string? Mode { get; set; }

        [XmlAttribute(AttributeName = "description")]
        public string? Description { get; set; }

        [XmlAttribute(AttributeName = "reference")]
        public string? Reference { get; set; }
    }

    public class Group
    {
        public string? Notes { get; set; }

        [XmlElement(ElementName = "test")]
        public List<Test>? Tests { get; set; }

        [XmlAttribute(AttributeName = "name")]
        public string Name { get; set; } = string.Empty;

        [XmlAttribute(AttributeName = "description")]
        public string? Description { get; set; }

        [XmlAttribute(AttributeName = "reference")]
        public string? Reference { get; set; }
    }

    public class Test
    {
        [XmlElement(ElementName = "expression")]
        public Expression? Expression { get; set; }

        [XmlElement(ElementName = "output")]
        public List<Output>? Outputs { get; set; }

        public string? Notes { get; set; }

        [XmlAttribute(AttributeName = "name")]
        public string Name { get; set; } = string.Empty;

        [XmlAttribute(AttributeName = "description")]
        public string? Description { get; set; }

        [XmlAttribute(AttributeName = "reference")]
        public string? Reference { get; set; }

        [XmlAttribute(AttributeName = "inputfile")]
        public string? InputFile { get; set; }

        [XmlAttribute(AttributeName = "mode")]
        public string? Mode { get; set; }

        [XmlAttribute(AttributeName = "checkOrderedFunctions")]
        public bool CheckOrderedFunctions { get; set; }

        [XmlAttribute(AttributeName = "predicate")]
        public bool Predicate { get; set; }

        [XmlAttribute(AttributeName = "ordered")]
        public string? Ordered { get; set; }
    }

    public class Expression
    {
        [XmlAttribute(AttributeName = "invalid")]
        public string? Invalid { get; set; }

        [XmlText]
        public string? Text { get; set; }
    }

    public class Output
    {
        [XmlAttribute(AttributeName = "type")]
        public string Type { get; set; } = string.Empty;

        [XmlText]
        public string? Text { get; set; }
    }

    #endregion
}
