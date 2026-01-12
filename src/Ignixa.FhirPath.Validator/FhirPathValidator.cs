// -------------------------------------------------------------------------------------------------
// Copyright (c) Ignixa Contributors. All rights reserved.
// Licensed under the MIT License. See LICENSE in the repo root for license information.
// -------------------------------------------------------------------------------------------------

using Ignixa.Abstractions;
using Ignixa.FhirPath.Analysis;
using Ignixa.FhirPath.Parser;
using Ignixa.Specification;
using FhirPathExpression = Ignixa.FhirPath.Expressions.Expression;

namespace Ignixa.FhirPath.Validator;

/// <summary>
/// Provides FhirPath expression validation using the Ignixa FhirPathAnalyzer.
/// </summary>
/// <remarks>
/// <para>
/// This validator wraps the <see cref="FhirPathAnalyzer"/> to provide a simple API
/// for validating FhirPath expressions against FHIR schemas.
/// </para>
/// <para>
/// The validator is multi-version capable through the <see cref="IFhirSchemaProvider"/>
/// abstraction, allowing validation against R4, R4B, R5, or R6 schemas.
/// </para>
/// <example>
/// <code>
/// var schema = new R5CoreSchemaProvider();
/// var validator = new FhirPathValidator(schema);
/// var result = validator.Validate("Patient.name.family", "Patient");
/// if (!result.IsValid)
/// {
///     foreach (var issue in result.GetErrors())
///     {
///         Console.WriteLine(issue.Message);
///     }
/// }
/// </code>
/// </example>
/// </remarks>
public sealed class FhirPathValidator
{
    private readonly IFhirSchemaProvider _schemaProvider;
    private readonly FhirPathAnalyzer _analyzer;
    private readonly FhirPathParser _parser;

    /// <summary>
    /// Initializes a new instance of the <see cref="FhirPathValidator"/> class.
    /// </summary>
    /// <param name="schemaProvider">The FHIR schema provider for type resolution.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="schemaProvider"/> is null.</exception>
    public FhirPathValidator(IFhirSchemaProvider schemaProvider)
    {
        ArgumentNullException.ThrowIfNull(schemaProvider);

        _schemaProvider = schemaProvider;
        _analyzer = new FhirPathAnalyzer(schemaProvider);
        _parser = new FhirPathParser();
    }

    /// <summary>
    /// Validates a FhirPath expression string against the specified root type.
    /// </summary>
    /// <param name="expression">The FhirPath expression string to validate.</param>
    /// <param name="rootTypeName">The root type name (e.g., "Patient", "Observation").</param>
    /// <returns>The validation result containing issues and inferred types.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="expression"/> or <paramref name="rootTypeName"/> is null.</exception>
    /// <example>
    /// <code>
    /// var result = validator.Validate("name.family", "Patient");
    /// if (result.IsValid)
    /// {
    ///     Console.WriteLine($"Expression returns: {string.Join(", ", result.TypeNames)}");
    /// }
    /// </code>
    /// </example>
    public ValidationResult Validate(string expression, string rootTypeName)
    {
        ArgumentNullException.ThrowIfNull(expression);
        ArgumentNullException.ThrowIfNull(rootTypeName);

        var analysisResult = _analyzer.Analyze(expression, rootTypeName);
        return new ValidationResult(analysisResult);
    }

    /// <summary>
    /// Validates a parsed FhirPath expression against the specified root type.
    /// </summary>
    /// <param name="expression">The parsed FhirPath expression to validate.</param>
    /// <param name="rootTypeName">The root type name (e.g., "Patient", "Observation").</param>
    /// <returns>The validation result containing issues and inferred types.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="expression"/> or <paramref name="rootTypeName"/> is null.</exception>
    /// <example>
    /// <code>
    /// var parser = new FhirPathParser();
    /// var parsed = parser.Parse("name.family");
    /// var result = validator.Validate(parsed, "Patient");
    /// </code>
    /// </example>
    public ValidationResult Validate(FhirPathExpression expression, string rootTypeName)
    {
        ArgumentNullException.ThrowIfNull(expression);
        ArgumentNullException.ThrowIfNull(rootTypeName);

        var analysisResult = _analyzer.Analyze(expression, rootTypeName);
        return new ValidationResult(analysisResult);
    }

    /// <summary>
    /// Parses a FhirPath expression string.
    /// </summary>
    /// <param name="expression">The FhirPath expression string to parse.</param>
    /// <returns>The parsed expression.</returns>
    /// <exception cref="FormatException">Thrown when the expression is not valid FhirPath.</exception>
    public FhirPathExpression Parse(string expression)
    {
        ArgumentNullException.ThrowIfNull(expression);
        return _parser.Parse(expression);
    }

    /// <summary>
    /// Tries to parse a FhirPath expression string.
    /// </summary>
    /// <param name="expression">The FhirPath expression string to parse.</param>
    /// <param name="result">The parsed expression if successful; otherwise, null.</param>
    /// <returns>True if parsing succeeded; otherwise, false.</returns>
    public bool TryParse(string expression, out FhirPathExpression? result)
    {
        try
        {
            result = _parser.Parse(expression);
            return true;
        }
        catch (FormatException)
        {
            result = null;
            return false;
        }
        catch (ArgumentException)
        {
            result = null;
            return false;
        }
    }

    /// <summary>
    /// Resolves an element path to its type name.
    /// </summary>
    /// <param name="elementPath">Element path like "Patient.name" or "DocumentReference.content.attachment".</param>
    /// <returns>The type name of the element (e.g., "HumanName", "Attachment"), or null if not found.</returns>
    /// <remarks>
    /// <para>
    /// This method navigates through the FHIR schema to resolve element paths.
    /// For example: "Patient.name" resolves to "HumanName".
    /// </para>
    /// <para>
    /// Supports nested paths like "DocumentReference.content.attachment" which resolves to "Attachment".
    /// Handles BackboneElement types by constructing the proper type path (e.g., "DocumentReference.Content").
    /// </para>
    /// </remarks>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="elementPath"/> is null.</exception>
    public string? ResolveElementPath(string elementPath)
    {
        ArgumentNullException.ThrowIfNull(elementPath);

        if (!elementPath.Contains('.'))
        {
            // No path, just a type name - return as-is if it's a known type
            return _schemaProvider.IsKnownType(elementPath) ? elementPath : null;
        }

        var parts = elementPath.Split('.');
        var rootTypeName = parts[0];
        var currentTypeName = rootTypeName;

        // Start with the root type
        var currentType = _schemaProvider.GetTypeDefinition(currentTypeName);
        if (currentType == null)
        {
            return null;
        }

        // Track the path for BackboneElement types
        var backbonePathParts = new List<string> { rootTypeName };

        // Navigate through each element in the path
        for (int i = 1; i < parts.Length; i++)
        {
            var elementName = parts[i];

            // Find the child element with this name
            var childElement = currentType.Children
                .FirstOrDefault(c => c.Info.Name.Equals(elementName, StringComparison.OrdinalIgnoreCase));

            if (childElement == null)
            {
                // Element not found
                return null;
            }

            // Get the type name from the child element
            // Use DefaultTypeName from ITypeExtended if available, otherwise use Info.Name
            string? childTypeName = null;
            if (childElement is ITypeExtended extendedType)
            {
                childTypeName = extendedType.DefaultTypeName;
            }

            // Fall back to Info.Name if DefaultTypeName is null
            childTypeName ??= childElement.Info.Name;

            if (string.IsNullOrEmpty(childTypeName))
            {
                return null;
            }

            // Check if this is a BackboneElement - we need to construct the proper path
            if (childTypeName.Equals("BackboneElement", StringComparison.OrdinalIgnoreCase) ||
                childTypeName.Equals("Element", StringComparison.OrdinalIgnoreCase))
            {
                // Construct the BackboneElement type path (e.g., "DocumentReference.Content")
                // We use TitleCase for consistency, though the schema provider handles case-insensitive lookups
                var titleCaseElementName = char.ToUpperInvariant(elementName[0]) + elementName.Substring(1);
                backbonePathParts.Add(titleCaseElementName);
                childTypeName = string.Join(".", backbonePathParts);
            }
            else
            {
                // Non-backbone element - reset the path tracking
                backbonePathParts = [rootTypeName];
            }

            // Get the type definition for the resolved type
            currentType = _schemaProvider.GetTypeDefinition(childTypeName);
            if (currentType == null)
            {
                return null;
            }

            currentTypeName = childTypeName;
        }

        return currentTypeName;
    }

    /// <summary>
    /// Validates a FhirPath expression against an element context path.
    /// </summary>
    /// <param name="expression">The FhirPath expression string to validate.</param>
    /// <param name="contextPath">The element path context (e.g., "Patient.name", "DocumentReference.content.attachment").</param>
    /// <param name="resolveContext">If true, resolves element paths to their types. If false, uses first segment as root type.</param>
    /// <returns>The validation result containing issues and inferred types.</returns>
    /// <remarks>
    /// <para>
    /// When <paramref name="resolveContext"/> is true and <paramref name="contextPath"/> is "Patient.name",
    /// the expression is validated against "HumanName" type.
    /// </para>
    /// <para>
    /// When <paramref name="resolveContext"/> is false, only the first segment (e.g., "Patient") is used
    /// as the root type (legacy behavior).
    /// </para>
    /// </remarks>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="expression"/> or <paramref name="contextPath"/> is null.</exception>
    /// <example>
    /// <code>
    /// // Validates "family.exists()" against HumanName type (resolved from Patient.name)
    /// var result = validator.ValidateWithContext("family.exists()", "Patient.name", resolveContext: true);
    /// </code>
    /// </example>
    public ValidationResult ValidateWithContext(string expression, string contextPath, bool resolveContext = true)
    {
        ArgumentNullException.ThrowIfNull(expression);
        ArgumentNullException.ThrowIfNull(contextPath);

        string rootTypeName;

        if (resolveContext && contextPath.Contains('.'))
        {
            // Resolve element path to its type
            var resolvedType = ResolveElementPath(contextPath);
            if (resolvedType == null)
            {
                // Could not resolve through ResolveElementPath - pass the full context path
                // to the analyzer. The schema provider handles case-insensitive lookups for
                // BackboneElement types (e.g., "ElementDefinition.slicing" -> "ElementDefinition.Slicing")
                rootTypeName = contextPath;
            }
            else
            {
                rootTypeName = resolvedType;
            }
        }
        else
        {
            // Use first segment as root type (legacy behavior)
            rootTypeName = contextPath.Contains('.') ? contextPath.Split('.')[0] : contextPath;
        }

        return Validate(expression, rootTypeName);
    }
}
